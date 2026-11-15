using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read and write contract over the return-attribution records of an opportunity (WI-0027). One record per
/// measurement date: re-attributing the same window replaces the numbers rather than appending a second opinion.
/// </summary>
public interface IPerformanceAttributionRepository
{
    /// <summary>Loads the recorded bars and contracts the attribution reads.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The inputs, or <c>null</c> when the opportunity does not exist.</returns>
    Task<PerformanceAttributionInputs?> ReadInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Finds the attribution recorded for one measurement date.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="measurementDate">Date the measurement applies to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded row, or <c>null</c> when that date has not been attributed.</returns>
    Task<PerformanceRecord?> FindAsync(
        Guid opportunityId,
        DateTime measurementDate,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a new attribution record against the opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="record">The attribution to record.</param>
    /// <returns>The staged record.</returns>
    PerformanceRecord Add(Guid opportunityId, PerformanceRecord record);

    /// <summary>Reads the recorded attributions of an opportunity, newest measurement first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded attributions.</returns>
    Task<IReadOnlyList<PerformanceRecord>> GetHistoryAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default);

    /// <summary>Commits the staged attribution.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
