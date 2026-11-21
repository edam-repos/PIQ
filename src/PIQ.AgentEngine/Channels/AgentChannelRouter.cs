using System.Threading.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Channels;

/// <summary>
/// Default <see cref="IAgentChannelRouter"/>: a bounded inbox and a bounded replies queue for each role, created up
/// front so every role has both before any agent exists (<c>WI-0030</c>).
/// </summary>
/// <remarks>
/// The channels are created in the constructor rather than lazily so that a missing queue is a programming error that
/// surfaces at composition time, not a message that vanishes at run time. The capacity comes from
/// <c>PIQ:Agents:Channels:Capacity</c> — one runaway producer must not be able to exhaust memory — and is validated
/// here as well as in <see cref="AgentOptions"/>, because a zero-capacity channel would silently deadlock the first
/// envelope it was given.
/// </remarks>
public sealed class AgentChannelRouter : IAgentChannelRouter
{
    private readonly Dictionary<PiqAgentRole, Channel<AgentMessageEnvelope>> _inboxes;
    private readonly Dictionary<PiqAgentRole, Channel<AgentMessageEnvelope>> _replies;

    /// <summary>Creates a bounded inbox and a bounded replies queue for each of the eight agent roles.</summary>
    /// <param name="capacity">Envelopes each queue holds before its producers wait; must be positive.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
    public AgentChannelRouter(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        Capacity = capacity;

        var options = new BoundedChannelOptions(capacity)
        {
            // Wait, not DropWrite or DropOldest: see IAgentChannelRouter — a dropped turn is an unreported loss.
            FullMode = BoundedChannelFullMode.Wait,

            // Any number of producers may enqueue and any number of readers may drain: the topology does not promise
            // one of each, and pinning it would make a second dispatcher a configuration error at run time.
            SingleReader = false,
            SingleWriter = false,

            // Continuations run on the thread pool; resuming a producer inline on a writer thread is how a full queue
            // turns into a stack of frames nobody expected.
            AllowSynchronousContinuations = false,
        };

        _inboxes = Enum.GetValues<PiqAgentRole>()
            .ToDictionary(role => role, _ => Channel.CreateBounded<AgentMessageEnvelope>(options));

        _replies = Enum.GetValues<PiqAgentRole>()
            .ToDictionary(role => role, _ => Channel.CreateBounded<AgentMessageEnvelope>(options));
    }

    /// <inheritdoc />
    public int Capacity { get; }

    /// <inheritdoc />
    public ValueTask EnqueueAsync(AgentMessageEnvelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var channel = envelope.Kind switch
        {
            AgentMessageKind.Request => GetInbox(envelope.Recipient),
            AgentMessageKind.Response => GetReplies(envelope.Recipient),
            _ => throw new ArgumentOutOfRangeException(
                nameof(envelope),
                envelope.Kind,
                "The envelope kind has no queue."),
        };

        // TryWrite first so the common case costs no state machine; when the queue is full, WriteAsync waits for
        // capacity instead of dropping the envelope, which is the whole point of bounding it.
        if (channel.Writer.TryWrite(envelope))
        {
            return ValueTask.CompletedTask;
        }

        return channel.Writer.WriteAsync(envelope, cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<AgentMessageEnvelope> ReadRequestsAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default) =>
        GetInbox(role).Reader.ReadAllAsync(cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<AgentMessageEnvelope> ReadRepliesAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default) =>
        GetReplies(role).Reader.ReadAllAsync(cancellationToken);

    /// <inheritdoc />
    public int QueuedRequests(PiqAgentRole role) => GetInbox(role).Reader.Count;

    /// <inheritdoc />
    public int QueuedReplies(PiqAgentRole role) => GetReplies(role).Reader.Count;

    /// <inheritdoc />
    public bool IsAccepting(PiqAgentRole role) =>
        !GetInbox(role).Reader.Completion.IsCompleted && !GetReplies(role).Reader.Completion.IsCompleted;

    /// <inheritdoc />
    public void CompleteAll()
    {
        foreach (var channel in _inboxes.Values)
        {
            channel.Writer.TryComplete();
        }

        foreach (var channel in _replies.Values)
        {
            channel.Writer.TryComplete();
        }
    }

    private Channel<AgentMessageEnvelope> GetInbox(PiqAgentRole role) =>
        _inboxes.TryGetValue(role, out var channel)
            ? channel
            : throw new ArgumentOutOfRangeException(nameof(role), role, "No inbox is provisioned for this agent role.");

    private Channel<AgentMessageEnvelope> GetReplies(PiqAgentRole role) =>
        _replies.TryGetValue(role, out var channel)
            ? channel
            : throw new ArgumentOutOfRangeException(nameof(role), role, "No replies queue is provisioned for this agent role.");
}
