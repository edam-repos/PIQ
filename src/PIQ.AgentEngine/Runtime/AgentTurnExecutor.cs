using System.Diagnostics;
using PIQ.AgentEngine.Audit;
using PIQ.AgentEngine.Channels;
using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Roles;

namespace PIQ.AgentEngine.Runtime;

/// <summary>
/// Runs one agent turn: attaches the role's prompt contract, builds the ask from the envelope, hands it to the model seam,
/// addresses the reply back to the sender and records the row that names what happened (<c>WI-0030</c>, <c>WI-0031</c>).
/// </summary>
/// <remarks>
/// <para>
/// The executor is the only place a model is consulted, so it is the only place a turn can be refused, and every exit —
/// answered, refused, failed, timed out, cancelled — writes exactly one audit row. A turn that produced no answer is
/// still a fact about the platform: "the engine was off", "the provider threw", "the turn overran its two minutes" are
/// different statements, and the row keeps them apart instead of reporting silence.
/// </para>
/// <para>
/// The row is written with a token of its own, not the caller's: a cancellation must not also suppress the record of
/// the cancellation.
/// </para>
/// <para>
/// The role's instruction comes from <see cref="IAgentRoleCatalog"/>, never from the message: a sender cannot write another
/// role's prompt, and the turn's request digest covers the prompt, so an explanation can be traced to the exact contract
/// that produced it.
/// </para>
/// </remarks>
public sealed class AgentTurnExecutor
{
    private readonly IAgentModelClient _modelClient;
    private readonly IAgentTurnAuditSink _auditSink;
    private readonly AgentOptions _options;
    private readonly IAgentRoleCatalog _roles;
    private readonly TimeProvider _timeProvider;
    private readonly AgentTurnBudget _budget;

    /// <summary>Creates the executor.</summary>
    /// <param name="modelClient">The provider-agnostic seam a turn is answered through.</param>
    /// <param name="auditSink">Where each turn is recorded.</param>
    /// <param name="options">Enable flag, turn timeout and temperature ceilings.</param>
    /// <param name="roles">The prompt contract and tool set of each role.</param>
    /// <param name="timeProvider">Clock for the recorded instant, so a test can pin it.</param>
    public AgentTurnExecutor(
        IAgentModelClient modelClient,
        IAgentTurnAuditSink auditSink,
        AgentOptions options,
        IAgentRoleCatalog roles,
        TimeProvider timeProvider,
        AgentTurnBudget? budget = null)
    {
        ArgumentNullException.ThrowIfNull(modelClient);
        ArgumentNullException.ThrowIfNull(auditSink);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _modelClient = modelClient;
        _auditSink = auditSink;
        _options = options;
        _roles = roles;
        _timeProvider = timeProvider;

        // A caller that does not configure a budget gets the platform default: the host registers a configured one, and a test
        // that omits it is not silently unbounded.
        _budget = budget ?? new AgentTurnBudget(
            AgentTurnBudget.DefaultWindowSeconds,
            AgentTurnBudget.DefaultTurnsPerWindow,
            null,
            timeProvider);
    }

    /// <summary>Runs the turn the envelope asks for.</summary>
    /// <param name="request">A request envelope addressed to the role that is running.</param>
    /// <param name="cancellationToken">Cancellation token; a cancelled turn is recorded and then propagated.</param>
    /// <returns>The audit row and, when the turn completed, the reply addressed to the request's sender.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentException">The envelope is not a request.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled the turn.</exception>
    public async Task<AgentTurnResult> ExecuteAsync(
        AgentMessageEnvelope request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Kind != AgentMessageKind.Request)
        {
            throw new ArgumentException("Only a request can be turned into an answer.", nameof(request));
        }

        var startedAt = _timeProvider.GetUtcNow();
        var startedTimestamp = Stopwatch.GetTimestamp();

        if (!_options.Enabled)
        {
            return await RecordAsync(
                    request,
                    modelRequest: null,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Refused,
                    $"{AgentOptions.SectionName}:Enabled is false, so the turn was refused before any model was consulted.",
                    modelId: _options.ModelClientId,
                    responseFingerprint: string.Empty)
                .ConfigureAwait(false);
        }

        // WAVE-6.1 (WI-0307): the per-role budget is spent before a model is consulted, and a spent window is recorded as a
        // refusal rather than queued silently.
        if (!_budget.TryAcquire(request.Recipient, startedAt))
        {
            return await RecordAsync(
                    request,
                    modelRequest: null,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Refused,
                    _budget.RefusalDetail(request.Recipient),
                    modelId: _options.ModelClientId,
                    responseFingerprint: string.Empty)
                .ConfigureAwait(false);
        }

        var modelRequest = new AgentModelRequest
        {
            Role = request.Recipient,
            SystemPrompt = _roles.Get(request.Recipient).SystemPrompt,
            Input = request.Input,
            EvidenceFingerprint = request.EvidenceFingerprint,
            OpportunityId = request.OpportunityId,
            TemperatureCeiling = _options.TemperatureCeilingFor(request.Recipient),
        };

        using var turn = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        if (_options.TurnTimeoutSeconds > 0)
        {
            turn.CancelAfter(TimeSpan.FromSeconds(_options.TurnTimeoutSeconds));
        }

        try
        {
            var response = await _modelClient.CompleteAsync(modelRequest, turn.Token).ConfigureAwait(false);

            return await RecordAsync(
                    request,
                    modelRequest,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Completed,
                    detail: string.Empty,
                    response.ModelId,
                    response.Fingerprint,
                    AgentMessageEnvelope.Reply(request, response))
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The caller gave up. The record is written and the cancellation then continues: swallowing it would make
            // an aborted request look like a completed turn.
            await RecordAsync(
                    request,
                    modelRequest,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Cancelled,
                    "The caller cancelled the turn before the model answered.",
                    _options.ModelClientId,
                    responseFingerprint: string.Empty)
                .ConfigureAwait(false);

            throw;
        }
        catch (OperationCanceledException)
        {
            // Not the caller's token, so it was the turn's own bound: a turn that never stops must not hold a role's
            // queue open, and "timed out" is a different fact from "cancelled".
            return await RecordAsync(
                    request,
                    modelRequest,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Failed,
                    $"The turn timed out after {_options.TurnTimeoutSeconds} second(s); no answer was recorded.",
                    _options.ModelClientId,
                    responseFingerprint: string.Empty)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // A provider that throws is recorded rather than retried or hidden: the turn produced no explanation, and
            // the row says which failure it was. The caller still gets a result, so one bad turn cannot stop a queue.
            return await RecordAsync(
                    request,
                    modelRequest,
                    startedAt,
                    startedTimestamp,
                    AgentTurnOutcome.Failed,
                    string.Create(
                        System.Globalization.CultureInfo.InvariantCulture,
                        $"The model client failed: {exception.GetType().Name}: {exception.Message}"),
                    _options.ModelClientId,
                    responseFingerprint: string.Empty)
                .ConfigureAwait(false);
        }
    }

    private async Task<AgentTurnResult> RecordAsync(
        AgentMessageEnvelope request,
        AgentModelRequest? modelRequest,
        DateTimeOffset startedAt,
        long startedTimestamp,
        AgentTurnOutcome outcome,
        string detail,
        string modelId,
        string responseFingerprint,
        AgentMessageEnvelope? response = null)
    {
        var record = new AgentTurnRecord
        {
            TurnId = Guid.NewGuid(),
            CorrelationId = request.CorrelationId,
            Role = request.Recipient,
            Sender = request.Sender,
            ModelId = modelId,
            RequestFingerprint = modelRequest?.Fingerprint ?? string.Empty,
            ResponseFingerprint = responseFingerprint,
            AnswerText = response?.Text ?? string.Empty,
            EvidenceFingerprint = request.EvidenceFingerprint,
            OpportunityId = request.OpportunityId,
            Outcome = outcome,
            Detail = detail,
            StartedAtUtc = startedAt,
            DurationMilliseconds = Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds,
        };

        // Never the caller's token: a cancelled turn is precisely the one whose record matters most.
        await _auditSink.RecordAsync(record, CancellationToken.None).ConfigureAwait(false);

        return new AgentTurnResult(record, response);
    }
}
