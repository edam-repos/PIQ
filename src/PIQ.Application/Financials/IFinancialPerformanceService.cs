using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;

namespace PIQ.Application.Financials;

/// <summary>
/// Read model of one segment's contribution (PIQ 05, Domain 5).
/// </summary>
/// <param name="SegmentName">Reporting segment.</param>
/// <param name="Revenue">Segment revenue.</param>
/// <param name="GrowthPercent">Segment growth percentage as reported.</param>
/// <param name="KeyDrivers">Primary drivers behind the result.</param>
/// <param name="NarrativeSummary">Narrative explanation of the outcome.</param>
public sealed record SegmentPerformanceModel(
    string SegmentName,
    decimal Revenue,
    decimal GrowthPercent,
    string KeyDrivers,
    string NarrativeSummary);

/// <summary>
/// What PIQ knows about one opportunity's reported financial history (WI-0020): the periods, the segment
/// breakdown, and the year-over-year comparison of the latest period against its prior-year counterpart.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Periods">Reported periods, oldest first.</param>
/// <param name="Segments">Latest segment breakdown, largest segment first.</param>
/// <param name="LatestGrowth">
/// Year-over-year comparison of the most recent comparable period, or <c>null</c> when the history is too
/// short to compare.
/// </param>
public sealed record FinancialHistoryModel(
    Guid OpportunityId,
    IReadOnlyList<FinancialPeriodModel> Periods,
    IReadOnlyList<SegmentPerformanceModel> Segments,
    YearOverYearGrowth? LatestGrowth);

/// <summary>
/// Orchestration contract over reported financial history (WI-0020). It reads the system of record and derives
/// growth; it never writes, because ingestion is the single write path for a reported fact (DEC-030).
/// </summary>
public interface IFinancialPerformanceService
{
    /// <summary>Reads the reported history, the segment breakdown and the latest year-over-year growth.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The history view; empty collections when nothing was collected yet.</returns>
    Task<FinancialHistoryModel> GetHistoryAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Computes year-over-year growth for every comparable period in the reported history.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One growth row per comparable period, oldest first.</returns>
    Task<IReadOnlyList<YearOverYearGrowth>> GetYearOverYearGrowthAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
