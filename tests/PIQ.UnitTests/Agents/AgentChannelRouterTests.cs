using System.Threading.Channels;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the in-process transport of WI-0030: a bounded inbox and a bounded replies queue per role, routing by recipient
/// and by kind, back-pressure that holds a producer rather than dropping a turn, and a completion that stops accepting
/// without losing what is already queued.
/// </summary>
public sealed class AgentChannelRouterTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public void EveryRoleHasAnEmptyInboxAndRepliesQueueBeforeAnyAgentExists()
    {
        var router = new AgentChannelRouter(8);

        // WAVE-6.1 added the platform sender as a role value; the router still opens a queue pair for every value.
        Assert.Equal(9, Enum.GetValues<PiqAgentRole>().Length);

        foreach (var role in Enum.GetValues<PiqAgentRole>())
        {
            Assert.Equal(0, router.QueuedRequests(role));
            Assert.Equal(0, router.QueuedReplies(role));
            Assert.True(router.IsAccepting(role));
        }
    }

    [Fact]
    public async Task ARequestLandsOnTheRecipientsInboxAndNowhereElse()
    {
        var router = new AgentChannelRouter(8);
        var request = Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "one");

        await router.EnqueueAsync(request);

        Assert.Equal(1, router.QueuedRequests(PiqAgentRole.RiskAnalyst));
        Assert.Equal(0, router.QueuedReplies(PiqAgentRole.RiskAnalyst));
        Assert.Equal(0, router.QueuedRequests(PiqAgentRole.Historian));
        Assert.Equal(0, router.QueuedReplies(PiqAgentRole.Historian));

        var delivered = await ReadOneAsync(router, PiqAgentRole.RiskAnalyst);

        Assert.Equal(request.MessageId, delivered.MessageId);
        Assert.Equal(request.Fingerprint, delivered.Fingerprint);
    }

    [Fact]
    public async Task AReplyLandsOnTheSendersRepliesQueueSoItCannotBeMistakenForATurn()
    {
        var router = new AgentChannelRouter(8);
        var request = Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "one");

        await router.EnqueueAsync(request);
        await router.EnqueueAsync(AgentMessageEnvelope.Reply(
            request,
            new AgentModelResponse { Text = "the recorded answer", ModelId = "piq-test-model" }));

        // The answer is waiting for the role that asked, not on an inbox a turn loop would drain.
        Assert.Equal(0, router.QueuedRequests(PiqAgentRole.Historian));
        Assert.Equal(1, router.QueuedReplies(PiqAgentRole.Historian));

        // And the recipient's inbox still holds exactly the one turn it was asked to run.
        Assert.Equal(1, router.QueuedRequests(PiqAgentRole.RiskAnalyst));
        Assert.Equal(0, router.QueuedReplies(PiqAgentRole.RiskAnalyst));
    }

    [Fact]
    public async Task AFullQueueHoldsTheProducerInsteadOfDroppingTheEnvelope()
    {
        var router = new AgentChannelRouter(2);

        await router.EnqueueAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "one"));
        await router.EnqueueAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "two"));

        Assert.Equal(2, router.QueuedRequests(PiqAgentRole.RiskAnalyst));

        // The bound is the queue's capacity: the third producer waits instead of growing the queue or losing its turn.
        var pending = router.EnqueueAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "three"));
        Assert.False(pending.IsCompleted);

        await ReadOneAsync(router, PiqAgentRole.RiskAnalyst);
        await pending;

        Assert.Equal(2, router.QueuedRequests(PiqAgentRole.RiskAnalyst));
    }

    [Fact]
    public async Task ACompletedRouterStopsAcceptingAndRefusesFurtherMessages()
    {
        var router = new AgentChannelRouter(4);
        var queued = Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "queued before completion");

        await router.EnqueueAsync(queued);
        router.CompleteAll();

        Assert.False(router.IsAccepting(PiqAgentRole.Historian));

        await Assert.ThrowsAsync<ChannelClosedException>(
            async () => await router.EnqueueAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst, "after")));

        // What was already queued stays readable: completing a queue is not discarding it.
        var delivered = await ReadOneAsync(router, PiqAgentRole.RiskAnalyst);
        Assert.Equal(queued.MessageId, delivered.MessageId);
    }

    [Fact]
    public void AZeroCapacityIsRefusedRatherThanDeadlocking()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AgentChannelRouter(0));
    }

    private static AgentMessageEnvelope Request(PiqAgentRole sender, PiqAgentRole recipient, string input) =>
        AgentMessageEnvelope.Request(sender, recipient, Correlation, input, "assessment-fingerprint");

    private static async Task<AgentMessageEnvelope> ReadOneAsync(IAgentChannelRouter router, PiqAgentRole role)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await foreach (var envelope in router.ReadRequestsAsync(role, timeout.Token))
        {
            return envelope;
        }

        throw new InvalidOperationException($"No request reached {role} before the queue completed.");
    }
}
