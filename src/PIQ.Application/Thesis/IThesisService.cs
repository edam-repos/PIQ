namespace PIQ.Application.Thesis;

/// <summary>
/// Orchestration contract for the living thesis (WI-0021): read it, submit a complete rationale with explicit
/// evidence, and record the outcome of evaluating one assumption against new evidence.
/// </summary>
/// <remarks>
/// A lifecycle transition audits state changes (who, when, from, to, why); a submission audits the body that
/// changed and who changed it (WI-0078). Both trails are written in the same unit of work as the change they
/// describe, so neither can be missing for a change that was persisted (<c>DEC-027</c>, <c>DEC-032</c>).
/// </remarks>
public interface IThesisService
{
    /// <summary>Reads the thesis belonging to an opportunity, with its audit history.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c> when the opportunity or its thesis does not exist.</returns>
    Task<ThesisModel?> GetByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Reads a thesis by its own identifier, with its audit history.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c> when it does not exist.</returns>
    Task<ThesisModel?> GetByIdAsync(Guid thesisId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Submits a complete thesis for an opportunity: the rationale, the assumptions, the risks and the
    /// catalysts, replacing the recorded evidence set. It adopts the thesis row ingestion already created rather
    /// than inserting a second one (WAVE-1.2 trap), and rejects a submission that breaks an invariant.
    /// </summary>
    /// <param name="draft">Complete thesis submission.</param>
    /// <param name="actor">Who is submitting, recorded on the content revision (WI-0078).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored thesis, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ThesisModel?> SubmitAsync(
        ThesisDraft draft,
        ThesisActor actor,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the recorded content revisions of a thesis, newest first — who changed which part of the thesis, and
    /// when (WI-0078).
    /// </summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The revision history; empty when the thesis was never submitted.</returns>
    Task<IReadOnlyList<ThesisContentRevisionModel>> GetRevisionsAsync(
        Guid thesisId,
        int take = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the outcome of evaluating one assumption against new evidence — the entry point through which
    /// contradictory fundamentals arrive (WI-0023). The status and confidence are stored as facts; the health
    /// score is not changed here, because recomputation is its own audited step.
    /// </summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="assumptionId">Assumption being evaluated.</param>
    /// <param name="validationStatus">One of <see cref="PIQ.Domain.Models.AssumptionValidationStatus"/>.</param>
    /// <param name="confidenceScore">Confidence that the assumption holds after the evaluation (0-100).</param>
    /// <param name="evaluatedAt">When the evidence was evaluated.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored thesis, or <c>null</c> when the thesis does not exist.</returns>
    Task<ThesisModel?> RecordAssumptionEvidenceAsync(
        Guid thesisId,
        Guid assumptionId,
        string validationStatus,
        decimal confidenceScore,
        DateTime evaluatedAt,
        CancellationToken cancellationToken = default);
}
