using PIQ.AgentEngine;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Guardrails;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Agents;

/// <summary>
/// Pins one agent turn (WI-0030): the ask the engine actually sends, the audit row every exit writes — answered,
/// refused, failed, timed out, cancelled — and the reply that is addressed back to whoever asked.
/// </summary>
public sealed class AgentTurnExecutorTests
{
    private static readonly Guid Correlation = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ATurnRecordsTheExplanationItProducedAgainstTheEvidenceItRead()
    {
        var client = new RecordingAgentModelClient();
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = Executor(client, sink, Enabled());
        var request = Request(PiqAgentRole.ThesisGuardian, PiqAgentRole.RiskAnalyst);

        var result = await executor.ExecuteAsync(request);

        Assert.True(result.IsCompleted);
        Assert.NotNull(result.Response);

        var record = Assert.Single(sink.Records);

        Assert.Equal(PiqAgentRole.RiskAnalyst, record.Role);
        Assert.Equal(PiqAgentRole.ThesisGuardian, record.Sender);
        Assert.Equal(Correlation, record.CorrelationId);
        Assert.Equal(RecordingAgentModelClient.ModelIdentifier, record.ModelId);
        Assert.Equal("assessment-fingerprint", record.EvidenceFingerprint);
        Assert.Equal(Now, record.StartedAtUtc);
        Assert.True(record.DurationMilliseconds >= 0);

        // The row names the ask the model received and the answer it gave, so "which explanation explained which
        // number" is answerable from the record alone (DEC-036, DEC-039).
        var sent = Assert.Single(client.Requests);
        Assert.Equal(sent.Fingerprint, record.RequestFingerprint);
        Assert.False(string.IsNullOrEmpty(record.ResponseFingerprint));
        Assert.Equal(AgentFingerprint.Digest($"agent-model-response|{RecordingAgentModelClient.ModelIdentifier}|test answer for RiskAnalyst"), record.ResponseFingerprint);
    }

    [Fact]
    public async Task TheReplyIsAddressedBackToTheSenderAndKeepsTheCorrelation()
    {
        var executor = Executor(new RecordingAgentModelClient(), new InMemoryAgentTurnAuditSink(), Enabled());
        var request = Request(PiqAgentRole.Historian, PiqAgentRole.IndustryAnalyst);

        var result = await executor.ExecuteAsync(request);

        Assert.NotNull(result.Response);
        var reply = result.Response!;

        Assert.Equal(AgentMessageKind.Response, reply.Kind);
        Assert.Equal(PiqAgentRole.IndustryAnalyst, reply.Sender);
        Assert.Equal(PiqAgentRole.Historian, reply.Recipient);
        Assert.Equal(request.CorrelationId, reply.CorrelationId);
        Assert.Equal(request.EvidenceFingerprint, reply.EvidenceFingerprint);
        Assert.Equal("test answer for IndustryAnalyst", reply.Text);
    }

    [Fact]
    public async Task ADisabledEngineRefusesTheTurnWithoutConsultingAModel()
    {
        var client = new RecordingAgentModelClient();
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = Executor(client, sink, new AgentOptions { Enabled = false });

        var result = await executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst));

        Assert.False(result.IsCompleted);
        Assert.Null(result.Response);
        Assert.Empty(client.Requests);

        var record = Assert.Single(sink.Records);

        Assert.Equal(AgentTurnOutcome.Refused, record.Outcome);
        Assert.Contains("Enabled is false", record.Detail, StringComparison.Ordinal);
        Assert.Equal(DeterministicAgentModelClient.Identifier, record.ModelId);
        Assert.Empty(record.RequestFingerprint);
    }

    [Fact]
    public async Task AFailingModelIsRecordedAsFailedAndProducesNoReply()
    {
        var client = new RecordingAgentModelClient(
            (_, _) => throw new InvalidOperationException("the provider refused the call"));
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = Executor(client, sink, Enabled());

        var result = await executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst));

        Assert.False(result.IsCompleted);
        Assert.Null(result.Response);

        var record = Assert.Single(sink.Records);

        Assert.Equal(AgentTurnOutcome.Failed, record.Outcome);
        Assert.Contains("InvalidOperationException", record.Detail, StringComparison.Ordinal);
        Assert.Contains("the provider refused the call", record.Detail, StringComparison.Ordinal);
        Assert.Equal(DeterministicAgentModelClient.Identifier, record.ModelId);
    }

    [Fact]
    public async Task ATurnThatOverrunsItsTimeoutIsRecordedAsFailed()
    {
        var client = new RecordingAgentModelClient(async (_, cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            return new AgentModelResponse { Text = "too late", ModelId = RecordingAgentModelClient.ModelIdentifier };
        });
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = Executor(
            client,
            sink,
            new AgentOptions { Enabled = true, TurnTimeoutSeconds = 1 });

        var result = await executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst));

        Assert.False(result.IsCompleted);
        Assert.Null(result.Response);

        var record = Assert.Single(sink.Records);

        Assert.Equal(AgentTurnOutcome.Failed, record.Outcome);
        Assert.Contains("timed out after 1 second", record.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACancelledTurnIsRecordedAndTheCancellationPropagates()
    {
        var client = new RecordingAgentModelClient((_, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(new AgentModelResponse { Text = "never", ModelId = "unused" });
        });
        var sink = new InMemoryAgentTurnAuditSink();
        var executor = Executor(client, sink, Enabled());

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.RiskAnalyst), cancelled.Token));

        // Swallowing the cancellation would make an aborted turn look like a completed one; not recording it would hide
        // that the platform asked and nobody answered.
        var record = Assert.Single(sink.Records);

        Assert.Equal(AgentTurnOutcome.Cancelled, record.Outcome);
        Assert.Contains("cancel", record.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheAskCarriesTheRoleCeilingAndARoleCannotRaiseIt()
    {
        var client = new RecordingAgentModelClient();
        var options = new AgentOptions
        {
            Enabled = true,
            TemperatureCeiling = 0.2m,
            RoleTemperatureCeilings = new Dictionary<PiqAgentRole, decimal>
            {
                [PiqAgentRole.Historian] = 0.05m,
                [PiqAgentRole.NewsAnalyst] = 0.9m,
            },
        };
        var executor = Executor(client, new InMemoryAgentTurnAuditSink(), options);

        await executor.ExecuteAsync(Request(PiqAgentRole.NewsAnalyst, PiqAgentRole.Historian));
        await executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.NewsAnalyst));

        Assert.Equal(0.05m, client.Requests[0].TemperatureCeiling);
        Assert.Equal(0.2m, client.Requests[1].TemperatureCeiling);
    }

    [Fact]
    public async Task TheAskCarriesTheRolesPromptContractNotOneTheSenderCouldWrite()
    {
        // The instruction comes from the role catalog, never from the message: a sender cannot write another role's
        // prompt, and the turn's digest covers the prompt, so an explanation is traceable to the contract that made it.
        var client = new RecordingAgentModelClient();
        var executor = Executor(client, new InMemoryAgentTurnAuditSink(), Enabled());

        await executor.ExecuteAsync(Request(PiqAgentRole.Historian, PiqAgentRole.ThesisGuardian));

        var contract = AgentRoleCatalog.Default.Get(PiqAgentRole.ThesisGuardian);

        var sent = Assert.Single(client.Requests);
        Assert.Equal(contract.SystemPrompt, sent.SystemPrompt);
        Assert.Contains(AgentGuardrail.Rule, sent.SystemPrompt, StringComparison.Ordinal);
        Assert.Equal(contract.Name, AgentRoleCatalog.Default.Get(sent.Role).Name);
    }

    private static AgentOptions Enabled() => new() { Enabled = true };

    private static AgentTurnExecutor Executor(
        IAgentModelClient client,
        IAgentTurnAuditSink sink,
        AgentOptions options) =>
        new(client, sink, options, AgentRoleCatalog.Default, new FixedTimeProvider(Now));

    private static AgentMessageEnvelope Request(PiqAgentRole sender, PiqAgentRole recipient) =>
        AgentMessageEnvelope.Request(
            sender,
            recipient,
            Correlation,
            "Where did the drawdown come from?",
            "assessment-fingerprint");
}

