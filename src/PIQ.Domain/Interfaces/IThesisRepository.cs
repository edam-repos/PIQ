using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read and write contract over the living thesis and its audit trail (WI-0021, WI-0022, WI-0023). Writes are
/// staged through <see cref="SaveChangesAsync"/> so a state change and its audit row commit together — a
/// transition that is not auditable must not be persisted at all.
/// </summary>
public interface IThesisRepository
{
    /// <summary>Loads a thesis with its assumptions, risks and catalysts for change tracking.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c> when it does not exist.</returns>
    Task<InvestmentThesis?> FindByIdAsync(Guid thesisId, CancellationToken cancellationToken = default);

    /// <summary>Loads the thesis belonging to an opportunity, tracking changes.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c> when the opportunity or its thesis does not exist.</returns>
    Task<InvestmentThesis?> FindByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Loads the thesis belonging to an opportunity without tracking changes, for reads.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c>.</returns>
    Task<InvestmentThesis?> ReadByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Loads a thesis by its own identifier without tracking changes, for reads.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The thesis, or <c>null</c>.</returns>
    Task<InvestmentThesis?> ReadByIdAsync(Guid thesisId, CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded lifecycle transitions of a thesis, oldest first.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The audit trail.</returns>
    Task<IReadOnlyList<ThesisLifecycleTransition>> GetTransitionsAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves the opportunity a thesis belongs to. The relationship is a shadow foreign key, so this is the
    /// only way a service can report which opportunity a thesis-id request was about.
    /// </summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The opportunity identifier, or <c>null</c> when the thesis does not exist.</returns>
    Task<Guid?> GetOpportunityIdAsync(Guid thesisId, CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded health assessments of a thesis, newest first.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The assessment history.</returns>
    Task<IReadOnlyList<ThesisHealthAssessment>> GetAssessmentsAsync(
        Guid thesisId,
        int take = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Attaches a new thesis to an existing opportunity. Ingestion already creates a thesis row with the
    /// opportunity, so this is the path for an opportunity that somehow lost its thesis — not the normal one.
    /// </summary>
    /// <param name="thesis">Thesis to insert.</param>
    /// <param name="opportunityId">Opportunity the thesis belongs to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The same thesis.</returns>
    Task<InvestmentThesis> AddAsync(
        InvestmentThesis thesis,
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Records a lifecycle transition row.</summary>
    /// <param name="transition">Audit row to insert.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The same row.</returns>
    Task<ThesisLifecycleTransition> AddTransitionAsync(
        ThesisLifecycleTransition transition,
        CancellationToken cancellationToken = default);

    /// <summary>Records a health assessment row.</summary>
    /// <param name="assessment">Assessment to insert.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The same row.</returns>
    Task<ThesisHealthAssessment> AddAssessmentAsync(
        ThesisHealthAssessment assessment,
        CancellationToken cancellationToken = default);

    /// <summary>Records a content revision row (WI-0078).</summary>
    /// <param name="revision">Revision to insert.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The same row.</returns>
    Task<ThesisContentRevision> AddRevisionAsync(
        ThesisContentRevision revision,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded content revisions of a thesis, newest first.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The revision history; empty when the thesis was never submitted.</returns>
    Task<IReadOnlyList<ThesisContentRevision>> GetRevisionsAsync(
        Guid thesisId,
        int take = 20,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the latest recorded content revision, or <c>null</c> when there is none.</summary>
    /// <param name="thesisId">Thesis identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The latest revision.</returns>
    Task<ThesisContentRevision?> GetLatestRevisionAsync(
        Guid thesisId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the theses that need a human decision — the ones whose last assessment raised the review flag or whose
    /// score is under the review threshold — worst score first (WI-0076).
    /// </summary>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The review queue; empty when nothing needs attention.</returns>
    Task<IReadOnlyList<ThesisReviewCandidate>> ListRequiringReviewAsync(
        int take = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the theses a scheduled recalculation should consider: every thesis that is not <c>Retired</c>. Whether
    /// the evidence actually moved is the health service's decision — it compares the fingerprint of what it read
    /// with the fingerprint recorded on the last assessment (WI-0075).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Thesis identifiers in a stable order.</returns>
    Task<IReadOnlyList<Guid>> ListAssessableThesisIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Commits every staged change — the thesis and its audit rows — as one unit of work.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
