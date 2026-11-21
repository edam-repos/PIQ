using System.Runtime.CompilerServices;
using PIQ.AgentEngine.Channels;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Runtime;

/// <summary>
/// The turn loop for one role: drains that role's inbox, runs each request through the <see cref="AgentTurnExecutor"/>
/// and routes the answer back to the role that asked (<c>WI-0030</c>).
/// </summary>
/// <remarks>
/// <para>
/// A dispatcher reads one role's inbox and nothing else, which is what keeps the topology loop-free: the answer it
/// produces is queued on the <em>sender's</em> replies queue (<c>DEC-056</c>), where a caller collects it, rather than
/// back on a role's inbox where a turn loop would pick it up as a fresh request.
/// </para>
/// <para>
/// The loop is a sequence rather than a background service on purpose: a host decides whether a role runs in-process
/// (this loop) or on a worker, and a test enumerates exactly as many turns as it queued. Nothing here starts a thread
/// that outlives the caller.
/// </para>
/// </remarks>
public sealed class AgentTurnDispatcher
{
    private readonly IAgentChannelRouter _router;
    private readonly AgentTurnExecutor _executor;

    /// <summary>Creates the dispatcher for one role's turns.</summary>
    /// <param name="router">Transport the turns arrive over and the answers leave through.</param>
    /// <param name="executor">Executes one request as one turn.</param>
    public AgentTurnDispatcher(IAgentChannelRouter router, AgentTurnExecutor executor)
    {
        ArgumentNullException.ThrowIfNull(router);
        ArgumentNullException.ThrowIfNull(executor);

        _router = router;
        _executor = executor;
    }

    /// <summary>Runs every request queued for <paramref name="role"/>, routing each answer back to its sender.</summary>
    /// <param name="role">Role whose inbox this loop drains.</param>
    /// <param name="cancellationToken">Cancellation token; it stops the loop between turns.</param>
    /// <returns>One result per turn, in the order the requests were queued.</returns>
    public async IAsyncEnumerable<AgentTurnResult> RunAsync(
        PiqAgentRole role,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var envelope in _router.ReadRequestsAsync(role, cancellationToken).ConfigureAwait(false))
        {
            var result = await _executor.ExecuteAsync(envelope, cancellationToken).ConfigureAwait(false);

            if (result.Response is not null)
            {
                await _router.EnqueueAsync(result.Response, cancellationToken).ConfigureAwait(false);
            }

            yield return result;
        }
    }
}
