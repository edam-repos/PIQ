using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read and write contract over the composite intelligence scores and their assessment history (WI-0025). Reads are
/// untracked snapshots of recorded facts; the write stages the scores on the opportunity and the assessment row and
/// commits them together, so a number nobody can trace back to its evidence is never persisted.
/// </summary>
public interface IOpportunityMetricsRepository
{
    /// <summary>
    /// Loads every recorded fact the seven MOIF dimensions may read, in one snapshot.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The snapshot, or <c>null</c> when the opportunity does not exist.</returns>
    Task<OpportunityScoringSnapshot?> ReadScoringInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Loads an opportunity for change tracking so its metrics can be rewritten.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tracked opportunity, or <c>null</c> when it does not exist.</returns>
    Task<OpportunityItem?> FindForUpdateAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Loads an opportunity, untracked, to report the scores currently stored on it.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The untracked opportunity, or <c>null</c> when it does not exist.</returns>
    Task<OpportunityItem?> GetAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new assessment row.</summary>
    /// <param name="assessment">Assessment to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The staged assessment.</returns>
    Task<OpportunityMetricAssessment> AddAssessmentAsync(
        OpportunityMetricAssessment assessment,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the most recent assessment recorded for an opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The latest assessment, or <c>null</c> when the opportunity has never been assessed.</returns>
    Task<OpportunityMetricAssessment?> GetLatestAssessmentAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the assessment history of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded assessments.</returns>
    Task<IReadOnlyList<OpportunityMetricAssessment>> GetAssessmentsAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default);

    /// <summary>Commits the staged scores and assessment as one unit of work.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
