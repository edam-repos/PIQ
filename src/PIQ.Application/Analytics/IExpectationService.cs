namespace PIQ.Application.Analytics;

/// <summary>
/// Write contract for recorded expectations (WI-0081). Until it existed the governance engine read a record the
/// platform could not produce: every expectation row came from a fixture or from another wave's ingestion.
/// </summary>
public interface IExpectationService
{
    /// <summary>
    /// Records one expectation against an opportunity, or answers with the unresolved row an identical submission
    /// repeats. The decision to write is taken by <see cref="PIQ.Domain.Analytics.ExpectationSubmissionRules"/>, so
    /// the API, this service and its tests agree about what a valid submission and a duplicate are.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity the expectation is filed against.</param>
    /// <param name="request">Measure and value submitted.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What happened, and the row that now holds the expectation.</returns>
    Task<ExpectationSubmissionResult> SubmitAsync(
        Guid opportunityId,
        ExpectationSubmissionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records what actually happened to one recorded expectation: the realised value, from which
    /// <see cref="PIQ.Domain.Analytics.ExpectationSubmissionRules.ApplyOutcome"/> derives the variance and the status.
    /// A recorded outcome is history, so an identical repeat writes nothing and a different one is refused until the
    /// platform can record a correction rather than overwrite one.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity the expectation belongs to.</param>
    /// <param name="expectationId">Identifier of the recorded expectation.</param>
    /// <param name="request">Realised value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What happened, and the resolved expectation.</returns>
    Task<ExpectationOutcomeResult> RecordOutcomeAsync(
        Guid opportunityId,
        Guid expectationId,
        ExpectationOutcomeRequest request,
        CancellationToken cancellationToken = default);
}
