namespace PIQ.Application.Thesis;

/// <summary>
/// Orchestration contract for assumption validation and health scoring (WI-0023): recompute
/// <c>ThesisHealthScore</c> from recorded evidence, persist the result with the evidence it used, and surface the
/// human-review flag when contradiction degrades it.
/// </summary>
public interface IThesisHealthService
{
    /// <summary>
    /// Recomputes the health score of a thesis from its recorded assumptions and records the assessment.
    /// </summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The assessment and the resulting thesis, or <c>null</c> when the thesis does not exist.</returns>
    Task<ThesisAssessmentModel?> AssessAsync(Guid thesisId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Recomputes the health score only when the recorded evidence has moved since the last assessment, and
    /// reports which of the three things happened (WI-0075). This is what a scheduled recalculation calls: an
    /// unchanged thesis writes nothing, so the assessment history stays a history of changes rather than a
    /// heartbeat.
    /// </summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the recalculation did.</returns>
    Task<ThesisRecalculationResult> RecalculateAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded assessment history of a thesis, newest first.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The assessment history; empty when the thesis was never assessed.</returns>
    Task<IReadOnlyList<ThesisHealthModel>> GetHistoryAsync(
        Guid thesisId,
        int take = 10,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// What one assessment produced: the recorded assessment plus the thesis it changed.
/// </summary>
/// <param name="Assessment">The recorded assessment.</param>
/// <param name="Thesis">The thesis as stored after the assessment.</param>
/// <param name="ReviewFlagRaised">
/// Whether this assessment raised the human-review flag where it was previously clear — the transition an
/// operator must be able to see, rather than having to diff two numbers.
/// </param>
public sealed record ThesisAssessmentModel(
    ThesisHealthModel Assessment,
    ThesisModel Thesis,
    bool ReviewFlagRaised);

/// <summary>What one recalculation did (WI-0075).</summary>
public enum ThesisRecalculationOutcome
{
    /// <summary>The evidence had moved and a new assessment was recorded.</summary>
    Assessed = 0,

    /// <summary>The evidence was unchanged, so nothing was written.</summary>
    Unchanged = 1,

    /// <summary>The thesis does not exist.</summary>
    NotFound = 2,
}

/// <summary>The outcome of a recalculation, with the assessment when one was recorded.</summary>
/// <param name="Outcome">Which of the three cases occurred.</param>
/// <param name="Assessment">The recorded assessment; <c>null</c> unless <paramref name="Outcome"/> is Assessed.</param>
public sealed record ThesisRecalculationResult(
    ThesisRecalculationOutcome Outcome,
    ThesisAssessmentModel? Assessment);
