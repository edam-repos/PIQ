namespace PIQ.Application.Analytics;

/// <summary>
/// Composite intelligence scoring for one opportunity (WI-0025): reads the recorded facts, runs the domain
/// calculation once, stores the scores on the aggregate and records the assessment that explains them.
/// </summary>
public interface IOpportunityMetricsService
{
    /// <summary>Reads the stored scores and the most recent assessment.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when the opportunity does not exist.</returns>
    Task<OpportunityMetricsStateModel?> GetStateAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Scores the opportunity from the recorded facts without persisting anything — the seven dimensions and the
    /// composite as they stand right now.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The live scorecard, or <c>null</c> when the opportunity does not exist.</returns>
    Task<OpportunityScorecardModel?> ScoreAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Computes the scores and records them with their evidence.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="adjustment">Points a recalibration asks to apply, or <c>null</c> for none.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded assessment, or a not-found outcome.</returns>
    Task<MetricsAssessmentResult> AssessAsync(
        Guid opportunityId,
        OpportunityScoreAdjustment? adjustment = null,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded assessment history of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded assessments; empty when the opportunity has never been assessed.</returns>
    Task<IReadOnlyList<OpportunityMetricsModel>> GetHistoryAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default);
}
