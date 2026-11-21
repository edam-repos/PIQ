using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the turn loop of WI-0030: a request queued for a role reaches that role, its answer is routed back to the sender
/// it came from, and every turn the loop ran left exactly one audit row.
/// </summary>
public sealed class AgentTurnDispatcherTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ARequestReachesTheRecipientAndItsAnswerComesBackToTheSender()
    {
        var router = new AgentChannelRouter(4);
        var executor = Executor(new InMemoryAgentTurnAuditSink());
        var dispatcher = new AgentTurnDispatcher(router, executor);

        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.ThesisGuardian,
            Correlation,
            "Which assumption did the filing contradict?",
            "assessment-fingerprint");

        await router.EnqueueAsync(request);

        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await foreach (var result in dispatcher.RunAsync(PiqAgentRole.ThesisGuardian, stop.Token))
        {
            Assert.True(result.IsCompleted);
            break;
        }

        // The answer is waiting for the role that asked, not on an inbox: the loop cannot pick its own answer up as the
        // next request (DEC-056).
        Assert.Equal(0, router.QueuedRequests(PiqAgentRole.Historian));
        Assert.Equal(1, router.QueuedReplies(PiqAgentRole.Historian));

        var reply = await ReadOneReplyAsync(router, PiqAgentRole.Historian);

        Assert.Equal(AgentMessageKind.Response, reply.Kind);
        Assert.Equal(PiqAgentRole.ThesisGuardian, reply.Sender);
        Assert.Equal(PiqAgentRole.Historian, reply.Recipient);
        Assert.Equal(Correlation, reply.CorrelationId);
        Assert.False(string.IsNullOrWhiteSpace(reply.Text));
    }

    [Fact]
    public async Task EveryTurnTheLoopRanIsAuditedExactlyOnce()
    {
        var router = new AgentChannelRouter(4);
        var sink = new InMemoryAgentTurnAuditSink();
        var dispatcher = new AgentTurnDispatcher(router, Executor(sink));

        await router.EnqueueAsync(AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.ThesisGuardian,
            Correlation,
            "first",
            "fingerprint-one"));
        await router.EnqueueAsync(AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.ThesisGuardian,
            Correlation,
            "second",
            "fingerprint-two"));

        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var results = new List<AgentTurnResult>();

        await foreach (var result in dispatcher.RunAsync(PiqAgentRole.ThesisGuardian, stop.Token))
        {
            results.Add(result);

            if (results.Count == 2)
            {
                break;
            }
        }

        Assert.Equal(2, results.Count);
        Assert.Equal(2, sink.Records.Count);
        Assert.All(sink.Records, record => Assert.Equal(PiqAgentRole.ThesisGuardian, record.Role));
        Assert.Equal(
            new[] { "fingerprint-one", "fingerprint-two" },
            sink.Records.Select(record => record.EvidenceFingerprint).ToArray());
    }

    private static AgentTurnExecutor Executor(IAgentTurnAuditSink sink) =>
        new(
            new RecordingAgentModelClient(),
            sink,
            new AgentOptions { Enabled = true },
            AgentRoleCatalog.Default,
            new FixedTimeProvider(Now));

    private static async Task<AgentMessageEnvelope> ReadOneReplyAsync(IAgentChannelRouter router, PiqAgentRole role)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await foreach (var envelope in router.ReadRepliesAsync(role, timeout.Token))
        {
            return envelope;
        }

        throw new InvalidOperationException($"No reply reached {role} before the queue completed.");
    }
}

