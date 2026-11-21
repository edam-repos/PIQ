using System.Globalization;
using PIQ.AgentEngine.Guardrails;
using PIQ.Domain.Interfaces;

namespace PIQ.AgentEngine.Tools;

/// <summary>
/// Reads the thesis behind an opportunity together with its latest recorded health assessment
/// (<c>WI-0031</c>): what the platform currently believes, how the assumptions stand and what the score was.
/// </summary>
/// <remarks>
/// The fingerprint an answer carries is the <em>assessment's</em> own evidence fingerprint when one exists, not a digest
/// of this tool's sentences: the explanation an agent writes is attached to the recorded number, and the number already
/// carries the fingerprint of the evidence it was computed from (<c>DEC-036</c>, <c>DEC-039</c>).
/// </remarks>
public sealed class ReadThesisTool : IAgentReadTool
{
    private readonly IThesisRepository _theses;

    /// <summary>Creates the tool.</summary>
    /// <param name="theses">Thesis reads, including the health assessment history.</param>
    /// <exception cref="ArgumentNullException"><paramref name="theses"/> is null.</exception>
    public ReadThesisTool(IThesisRepository theses)
    {
        ArgumentNullException.ThrowIfNull(theses);

        _theses = theses;
    }

    /// <inheritdoc />
    public string Name => AgentToolNames.ReadThesis;

    /// <inheritdoc />
    public string Description =>
        "Reads the opportunity's thesis, its assumptions and the latest recorded health assessment, with the evidence fingerprint the score was computed from.";

    /// <inheritdoc />
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!AgentToolArguments.TryGetOpportunityId(call, out var opportunityId))
        {
            return AgentToolArguments.NoOpportunity(call, "a thesis");
        }

        var thesis = await _theses.FindByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (thesis is null)
        {
            return AgentToolResult.NotFound(
                call,
                "No thesis is recorded for this opportunity, so there is nothing to explain about it yet.");
        }

        var latest = (await _theses
                .GetAssessmentsAsync(thesis.ThesisId, 1, cancellationToken)
                .ConfigureAwait(false))
            .FirstOrDefault();

        var evidence = new List<string>
        {
            string.Create(CultureInfo.InvariantCulture, $"statement: {thesis.ThesisStatement}"),
            string.Create(
                CultureInfo.InvariantCulture,
                $"lifecycle {thesis.LifecycleState}; health {thesis.ThesisHealthScore}; confidence {thesis.ConfidenceScore}; predictability {thesis.PredictabilityScore}; requires review {thesis.RequiresHumanReview}"),
            string.Create(
                CultureInfo.InvariantCulture,
                $"assumptions: {thesis.Assumptions.Count} recorded, {thesis.Assumptions.Count(assumption => string.Equals(assumption.ValidationStatus, "Challenged", StringComparison.OrdinalIgnoreCase))} challenged, {thesis.Assumptions.Count(assumption => string.Equals(assumption.ValidationStatus, "Contradicted", StringComparison.OrdinalIgnoreCase))} contradicted"),
            latest is null
                ? "no health assessment has been recorded for this thesis yet"
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"last assessment {latest.AssessedAt:yyyy-MM-dd}: health {latest.ThesisHealthScore} over {latest.AssumptionCount} assumption(s), {latest.ChallengedCount} challenged, {latest.ContradictedCount} contradicted — {latest.Rationale}"),
        };

        var fingerprint = string.IsNullOrWhiteSpace(latest?.EvidenceFingerprint)
            ? AgentGuardrail.EvidenceFingerprint(Name, evidence)
            : latest!.EvidenceFingerprint;

        return AgentToolResult.Answered(call, evidence, fingerprint);
    }
}
