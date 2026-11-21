using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read and write contract over expectation-governance scenario assessments (WI-0026). The read returns one
/// opportunity's recorded expectation rows, the metrics already stored on it and its latest assessment; the write
/// stages a new assessment and commits it as one unit of work, so a scenario range can always be traced back to the
/// facts it was derived from.
/// </summary>
public interface IExpectationGovernanceRepository
{
    /// <summary>Loads the facts one expectation-governance analysis reads for an opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The snapshot, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ExpectationGovernanceSnapshot?> ReadAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a new expectation-governance assessment row.</summary>
    /// <param name="assessment">Assessment to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The staged assessment.</returns>
    Task<ExpectationScenarioAssessment> AddAssessmentAsync(
        ExpectationScenarioAssessment assessment,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads one recorded expectation for change tracking, so its outcome can be recorded on it. Scoped to the
    /// opportunity as well as the identifier: an outcome attached to another opportunity's expectation would be an
    /// audit record about the wrong company (WI-0089).
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity the expectation belongs to.</param>
    /// <param name="expectationId">Identifier of the recorded expectation.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tracked expectation, or <c>null</c> when no such row belongs to that opportunity.</returns>
    Task<RecordedExpectation?> FindExpectationForUpdateAsync(
        Guid opportunityId,
        Guid expectationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages a newly submitted expectation row against an opportunity. The owner is a shadow key on the table, so it
    /// is carried explicitly rather than inferred from a navigation the model does not expose (WI-0081).
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity the expectation is filed against.</param>
    /// <param name="record">Expectation to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The identifier the row was assigned.</returns>
    Task<Guid> AddExpectationAsync(
        Guid opportunityId,
        ExpectationRecord record,
        CancellationToken cancellationToken = default);

    /// <summary>Commits the staged assessment or expectation as one unit of work.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
