using System.Globalization;
using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Interfaces;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Reads the latest recorded composite assessment of an opportunity (<c>WI-0031</c>): the five scores, how many of the
/// seven dimensions the evidence could score, and the rationale the calculator wrote.
/// </summary>
/// <remarks>
/// It reads the <em>recorded</em> assessment and says so when there is none. The live composite is a calculation — a
/// number with no row behind it — and attaching an explanation to it would produce a paragraph that no later reader
/// could tie to a recorded fact (<c>DEC-036</c>).
/// </remarks>
public sealed class ReadMetricsTool : IAgentReadTool
{
    private readonly IOpportunityMetricsRepository _metrics;

    /// <summary>Creates the tool.</summary>
    /// <param name="metrics">Recorded composite assessments of an opportunity.</param>
    /// <exception cref="ArgumentNullException"><paramref name="metrics"/> is null.</exception>
    public ReadMetricsTool(IOpportunityMetricsRepository metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);

        _metrics = metrics;
    }

    /// <inheritdoc />
    public string Name => AgentToolNames.ReadMetrics;

    /// <inheritdoc />
    public string Description =>
        "Reads the latest recorded composite assessment — opportunity, risk, confidence, predictability, thesis health and event sensitivity — with the fingerprint of the evidence it was computed from.";

    /// <inheritdoc />
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!AgentToolArguments.TryGetOpportunityId(call, out var opportunityId))
        {
            return AgentToolArguments.NoOpportunity(call, "a composite assessment");
        }

        var assessment = await _metrics
            .GetLatestAssessmentAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (assessment is null)
        {
            return AgentToolResult.NotFound(
                call,
                "No composite assessment has been recorded for this opportunity. The live score is a calculation, not a record an explanation may be attached to.");
        }

        var evidence = new List<string>
        {
            string.Create(
                CultureInfo.InvariantCulture,
                $"opportunity score {assessment.OpportunityScore} over {assessment.AvailableDimensionCount} of 7 available dimensions"),
            string.Create(
                CultureInfo.InvariantCulture,
                $"risk {assessment.RiskScore} (higher is riskier), confidence {assessment.ConfidenceScore}, predictability {assessment.PredictabilityScore}, event sensitivity {assessment.EventSensitivityScore}"),
            assessment.ThesisHealthScore is { } health
                ? string.Create(CultureInfo.InvariantCulture, $"thesis health at assessment time {health}")
                : "thesis health was not assessable when the composite was recorded",
            string.Create(
                CultureInfo.InvariantCulture,
                $"recorded {assessment.CalculatedAt:yyyy-MM-dd HH:mm} UTC: {assessment.Rationale}"),
        };

        if (assessment.TriggerEventId is { } trigger)
        {
            evidence.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"recalibrated by event {trigger}: opportunity {assessment.OpportunityAdjustment}, risk {assessment.RiskAdjustment}, confidence {assessment.ConfidenceAdjustment}"));
        }

        return AgentToolResult.Answered(
            call,
            evidence,
            string.IsNullOrWhiteSpace(assessment.EvidenceFingerprint)
                ? AgentGuardrail.EvidenceFingerprint(Name, evidence)
                : assessment.EvidenceFingerprint);
    }
}
