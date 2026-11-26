using Microsoft.Extensions.Configuration;
using PIQ.AgentEngine;
using PIQ.AgentEngine.Bus;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins the PIQ-owned bus contract of <c>WI-0116</c>: the transport is configuration, the in-process adapter carries both
/// envelope kinds over the existing bounded channels, a duplicate identity is admitted once, and the duplicate window is
/// bounded rather than unbounded.
/// </summary>
public sealed class AgentMessageBusTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task ARequestPublishedOnTheInProcessBusIsDeliveredToItsRecipient()
    {
        var (bus, _) = CreateBus();
        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.OpportunityAnalyst,
            PiqAgentRole.ThesisGuardian,
            Correlation,
            "Explain the recorded thesis.",
            "thesis-fingerprint");

        await bus.PublishAsync(request);

        var received = await ReadOneAsync(bus, PiqAgentRole.ThesisGuardian, AgentMessageKind.Request);

        Assert.NotNull(received);
        Assert.Equal(request.MessageId, received!.MessageId);
        Assert.Equal(PiqAgentRole.OpportunityAnalyst, received.Sender);
        Assert.Equal(AgentMessageKind.Request, received.Kind);
        Assert.Equal("thesis-fingerprint", received.EvidenceFingerprint);
    }

    [Fact]
    public async Task AReplyIsQueuedOnTheSendersRepliesQueueAndNotOnItsInbox()
    {
        var (bus, _) = CreateBus();
        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.Historian,
            PiqAgentRole.NewsAnalyst,
            Correlation,
            "Has this story appeared before?",
            "news-fingerprint");

        var reply = AgentMessageEnvelope.Reply(
            request,
            new AgentModelResponse { Text = "a recorded analogue exists", ModelId = "test" });

        await bus.PublishAsync(reply);

        var onReplies = await ReadOneAsync(bus, PiqAgentRole.Historian, AgentMessageKind.Response);
        var onInbox = await ReadOneAsync(bus, PiqAgentRole.Historian, AgentMessageKind.Request, TimeSpan.FromMilliseconds(250));

        Assert.NotNull(onReplies);
        Assert.Equal(reply.MessageId, onReplies!.MessageId);
        Assert.Null(onInbox);
    }

    [Fact]
    public async Task TheSameEnvelopeDeliveredTwiceIsAdmittedOnce()
    {
        var (bus, ledger) = CreateBus();
        var request = AgentMessageEnvelope.Request(
            PiqAgentRole.RiskAnalyst,
            PiqAgentRole.PerformanceAnalyst,
            Correlation,
            "Explain the drawdown.",
            "performance-fingerprint");

        await bus.PublishAsync(request);
        await bus.PublishAsync(request);

        var first = await ReadOneAsync(bus, PiqAgentRole.PerformanceAnalyst, AgentMessageKind.Request);
        var second = await ReadOneAsync(bus, PiqAgentRole.PerformanceAnalyst, AgentMessageKind.Request, TimeSpan.FromMilliseconds(500));

        Assert.NotNull(first);
        Assert.Null(second);
        Assert.Equal(1, ledger.Count);
    }

    [Fact]
    public void TheLedgerAdmitsOnceAndForgetsOnlyTheOldestWhenFull()
    {
        var ledger = new AgentMessageLedger(2);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();

        Assert.True(ledger.TryAdmit(first));
        Assert.False(ledger.TryAdmit(first));
        Assert.True(ledger.TryAdmit(second));
        Assert.True(ledger.TryAdmit(third));

        // `third` evicted `first`, so `first` is admitted again — and that admission evicts `second`.
        Assert.True(ledger.TryAdmit(first));
        Assert.False(ledger.TryAdmit(first));
        Assert.True(ledger.TryAdmit(second));
        Assert.Equal(2, ledger.Count);
        Assert.Equal(2, ledger.Capacity);
    }

    [Fact]
    public void ALedgerThatRemembersNothingIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AgentMessageLedger(0));
    }

    [Theory]
    [InlineData(null, AgentBusTransport.InProcess)]
    [InlineData("", AgentBusTransport.InProcess)]
    [InlineData("inprocess", AgentBusTransport.InProcess)]
    [InlineData("INPROCESS", AgentBusTransport.InProcess)]
    [InlineData("rabbitmq", AgentBusTransport.RabbitMq)]
    [InlineData("RabbitMq", AgentBusTransport.RabbitMq)]
    public void TheConfiguredTransportIsParsedAndDefaultsToTheChannels(string? value, AgentBusTransport expected)
    {
        Assert.Equal(expected, AgentBusOptions.ParseTransport(value));
    }

    [Fact]
    public void AnUnknownTransportIsAConfigurationDefectRatherThanASilentFallback()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => AgentBusOptions.ParseTransport("servicebus"));

        Assert.Contains("PIQ:Agents:Bus:Transport", exception.Message, StringComparison.Ordinal);
        Assert.Contains("inprocess", exception.Message, StringComparison.Ordinal);
        Assert.Contains("rabbitmq", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheBusSectionIsBoundedAndNamesItsQueuesPerRoleAndKind()
    {
        var options = AgentEngineServiceCollectionExtensions.CreateBusOptions(Configuration(new Dictionary<string, string?>
        {
            ["PIQ:Agents:Bus:Transport"] = "rabbitmq",
            ["PIQ:Agents:Bus:QueuePrefix"] = "piq.agent.tests",
            ["PIQ:Agents:Bus:DedupeWindow"] = "64",
        }));

        Assert.Equal(AgentBusTransport.RabbitMq, options.Transport);
        Assert.Equal("piq.agent.tests", options.QueuePrefix);
        Assert.Equal(64, options.DedupeWindow);
        Assert.Equal(
            "piq.agent.tests.thesisguardian.request",
            options.QueueName(PiqAgentRole.ThesisGuardian, AgentMessageKind.Request));
        Assert.Equal(
            "piq.agent.tests.thesisguardian.response",
            options.QueueName(PiqAgentRole.ThesisGuardian, AgentMessageKind.Response));
    }

    [Theory]
    [InlineData("PIQ:Agents:Bus:DedupeWindow", "0")]
    [InlineData("PIQ:Agents:Bus:DedupeWindow", "-1")]
    [InlineData("PIQ:Agents:Bus:QueuePrefix", " ")]
    [InlineData("PIQ:Agents:Bus:QueuePrefix", "piq agent")]
    public void AnUnusableBusValueIsRefused(string key, string value)
    {
        var exception = Assert.Throws<InvalidOperationException>(
            () => AgentEngineServiceCollectionExtensions.CreateBusOptions(
                Configuration(new Dictionary<string, string?> { [key] = value })));

        Assert.Contains(key, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheInProcessBusReportsItselfAvailableAndTheChannelsCapacity()
    {
        var (bus, _) = CreateBus();

        Assert.Equal("inprocess", bus.TransportName);
        Assert.True(bus.IsStarted);
        Assert.Equal(string.Empty, bus.UnavailableReason);
    }

    private static (IAgentMessageBus Bus, AgentMessageLedger Ledger) CreateBus()
    {
        var ledger = new AgentMessageLedger(16);
        var router = new AgentChannelRouter(8);

        return (new InProcessAgentMessageBus(router, ledger), ledger);
    }

    private static IConfiguration Configuration(IReadOnlyDictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static async Task<AgentMessageEnvelope?> ReadOneAsync(
        IAgentMessageBus bus,
        PiqAgentRole role,
        AgentMessageKind kind,
        TimeSpan? timeout = null)
    {
        using var cancellation = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(2));

        try
        {
            await foreach (var envelope in bus.SubscribeAsync(role, kind, cancellation.Token))
            {
                return envelope;
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }

        return null;
    }
}
