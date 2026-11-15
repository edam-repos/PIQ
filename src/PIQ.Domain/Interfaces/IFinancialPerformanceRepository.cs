using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read contract over reported financial history and segment performance (WI-0020). Reads only: the rows are
/// written by the single ingestion path (<c>CanonicalIngestionService</c>), and adding a second writer here
/// would make two facts out of one filing (PIQ 07 §5, DEC-030).
/// </summary>
public interface IFinancialPerformanceRepository
{
    /// <summary>Reads reported periods for an opportunity, oldest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The statement history; empty when none was collected.</returns>
    Task<IReadOnlyList<FinancialPeriod>> GetPeriodsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the latest reported segment breakdown for an opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Segment rows ordered by revenue, largest first.</returns>
    Task<IReadOnlyList<SegmentPerformance>> GetSegmentsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the single most recent reported period, or <c>null</c> when the history is empty.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The latest period.</returns>
    Task<FinancialPeriod?> GetLatestPeriodAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}
