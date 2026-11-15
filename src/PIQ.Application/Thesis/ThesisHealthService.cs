using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Thesis;

/// <summary>
/// Default <see cref="IThesisHealthService"/> (WI-0023): applies <see cref="ThesisHealthCalculator"/> — a pure
/// function in the domain — persists the score with the evidence fingerprint it used, and records the assessment.
/// The score is computed from recorded evidence only; a model may explain it, never set it (<c>AGENTS.md</c> §2,
/// §4, DEC-026).
/// </summary>
/// <remarks>
/// A degraded score does not move the lifecycle state. Turning a thesis <c>Challenged</c> is a decision with an
/// author and a reason, so it is taken through the transition service; analytics determines the fact, the
/// transition records the decision.
/// </remarks>
public sealed class ThesisHealthService : IThesisHealthService
{
    private const int LatestAssessmentCount = 1;

    private readonly IThesisRepository _theses;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="theses">Thesis reads and writes, including the assessment history.</param>
    /// <param name="timeProvider">Clock for the recorded assessment instant.</param>
    public ThesisHealthService(IThesisRepository theses, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(theses);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _theses = theses;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ThesisAssessmentModel?> AssessAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default)
    {
        var result = await EvaluateAsync(thesisId, onlyWhenEvidenceChanged: false, cancellationToken)
            .ConfigureAwait(false);

        return result.Assessment;
    }

    /// <inheritdoc />
    public Task<ThesisRecalculationResult> RecalculateAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default) =>
        EvaluateAsync(thesisId, onlyWhenEvidenceChanged: true, cancellationToken);

    /// <summary>
    /// Computes the score, records it when the caller wants it recorded, and reports which case occurred. The
    /// on-demand assessment always records; the scheduled recalculation records only when the evidence moved, so a
    /// job that runs weekly cannot fill the history with identical rows (WI-0075).
    /// </summary>
    private async Task<ThesisRecalculationResult> EvaluateAsync(
        Guid thesisId,
        bool onlyWhenEvidenceChanged,
        CancellationToken cancellationToken)
    {
        var thesis = await _theses.FindByIdAsync(thesisId, cancellationToken).ConfigureAwait(false);
        if (thesis is null)
        {
            return new ThesisRecalculationResult(ThesisRecalculationOutcome.NotFound, null);
        }

        var opportunityId = await _theses.GetOpportunityIdAsync(thesisId, cancellationToken).ConfigureAwait(false);
        var wasFlagged = thesis.RequiresHumanReview;
        var result = ThesisHealthCalculator.Compute(thesis.Assumptions);

        if (onlyWhenEvidenceChanged)
        {
            var latest = (await _theses
                    .GetAssessmentsAsync(thesisId, LatestAssessmentCount, cancellationToken)
                    .ConfigureAwait(false))
                .FirstOrDefault();

            if (latest is not null &&
                string.Equals(
                    latest.EvidenceFingerprint,
                    result.EvidenceFingerprint,
                    StringComparison.Ordinal))
            {
                return new ThesisRecalculationResult(ThesisRecalculationOutcome.Unchanged, null);
            }
        }

        var assessedAt = _timeProvider.GetUtcNow().UtcDateTime;

        if (result.IsAssessable)
        {
            thesis.ThesisHealthScore = result.Score;
            thesis.RequiresHumanReview = result.RequiresHumanReview;
        }

        thesis.LastHealthAssessmentAt = assessedAt;

        var assessment = await _theses
            .AddAssessmentAsync(
                new ThesisHealthAssessment
                {
                    AssessmentId = Guid.NewGuid(),
                    ThesisId = thesis.ThesisId,
                    OpportunityId = opportunityId ?? Guid.Empty,
                    ThesisHealthScore = thesis.ThesisHealthScore,
                    IsAssessable = result.IsAssessable,
                    RequiresHumanReview = thesis.RequiresHumanReview,
                    AssumptionCount = result.AssumptionCount,
                    ValidatedCount = result.ValidatedCount,
                    ChallengedCount = result.ChallengedCount,
                    ContradictedCount = result.ContradictedCount,
                    UnverifiedCount = result.UnverifiedCount,
                    EvidenceFingerprint = result.EvidenceFingerprint,
                    Rationale = result.Rationale,
                    AssessedAt = assessedAt,
                },
                cancellationToken)
            .ConfigureAwait(false);

        // The score, the review flag and the assessment row are one unit of work: a number nobody can trace back
        // to its evidence is exactly what this work item exists to prevent.
        await _theses.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var transitions = await _theses.GetTransitionsAsync(thesis.ThesisId, cancellationToken).ConfigureAwait(false);
        var thesisModel = ThesisModelFactory.Create(
            thesis,
            opportunityId ?? Guid.Empty,
            transitions,
            assessment);

        return new ThesisRecalculationResult(
            ThesisRecalculationOutcome.Assessed,
            new ThesisAssessmentModel(
                ThesisModelFactory.ToModel(assessment),
                thesisModel,
                ReviewFlagRaised: !wasFlagged && thesis.RequiresHumanReview));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ThesisHealthModel>> GetHistoryAsync(
        Guid thesisId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        var assessments = await _theses
            .GetAssessmentsAsync(thesisId, take, cancellationToken)
            .ConfigureAwait(false);

        return assessments.Select(ThesisModelFactory.ToModel).ToArray();
    }
}
