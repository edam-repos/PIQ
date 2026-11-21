using System.Globalization;
using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Interfaces;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Reads the event recalibrations recorded for an opportunity (<c>WI-0031</c>): what happened, how the calculation
/// classified it, how far it moved the scores and whether it asked for a person.
/// </summary>
/// <remarks>
/// A recalibration row carries no fingerprint of its own, so the answer's fingerprint is a digest of the facts this tool
/// read (<see cref="AgentGuardrail.EvidenceFingerprint"/>) — still a function of the record and never of the clock
/// (<c>DEC-039</c>), and the row's identifier travels in the evidence so a reader can find it.
/// </remarks>
public sealed class ReadEventsTool : IAgentReadTool
{
    private readonly IEventRecalibrationRepository _recalibrations;

    /// <summary>Creates the tool.</summary>
    /// <param name="recalibrations">Recorded event recalibrations.</param>
    /// <exception cref="ArgumentNullException"><paramref name="recalibrations"/> is null.</exception>
    public ReadEventsTool(IEventRecalibrationRepository recalibrations)
    {
        ArgumentNullException.ThrowIfNull(recalibrations);

        _recalibrations = recalibrations;
    }

    /// <inheritdoc />
    public string Name => AgentToolNames.ReadEvents;

    /// <inheritdoc />
    public string Description =>
        "Reads the event recalibrations recorded for the opportunity: classification, magnitude, the three score adjustments and the rationale.";

    /// <inheritdoc />
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!AgentToolArguments.TryGetOpportunityId(call, out var opportunityId))
        {
            return AgentToolArguments.NoOpportunity(call, "an event recalibration");
        }

        var take = AgentToolArguments.GetTake(call);

        var recorded = await _recalibrations
            .GetRecalibrationsAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        if (recorded.Count == 0)
        {
            return AgentToolResult.NotFound(
                call,
                "No event has been recalibrated for this opportunity, so there is no event history to explain.");
        }

        var evidence = recorded
            .Select(recalibration => string.Create(
                CultureInfo.InvariantCulture,
                $"{recalibration.OccurredAt:yyyy-MM-dd} {recalibration.RecalibrationId:N}: {recalibration.EventType} '{recalibration.EventTitle}' classified {recalibration.Classification} at magnitude {recalibration.Magnitude}; opportunity {recalibration.OpportunityAdjustment}, risk {recalibration.RiskAdjustment}, confidence {recalibration.ConfidenceAdjustment}; {recalibration.ImpactedAssumptionCount} assumption(s) implicated — {recalibration.Rationale}"))
            .ToList();

        return AgentToolResult.Answered(call, evidence, AgentGuardrail.EvidenceFingerprint(Name, evidence));
    }
}
