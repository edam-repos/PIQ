using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Financials;

/// <summary>
/// Default <see cref="IFinancialPerformanceService"/>: reads the reported rows PIQ already holds and derives
/// the year-over-year comparison with <see cref="FinancialGrowthCalculator"/>. The growth definition — same
/// fiscal quarter a year earlier, within the calculator's tolerance — lives in one place and is not
/// recomputed a second way (DEC-028).
/// </summary>
public sealed class FinancialPerformanceService : IFinancialPerformanceService
{
    private readonly IFinancialPerformanceRepository _financials;

    /// <summary>Creates the service.</summary>
    /// <param name="financials">Reported history and segment reads.</param>
    public FinancialPerformanceService(IFinancialPerformanceRepository financials)
    {
        ArgumentNullException.ThrowIfNull(financials);

        _financials = financials;
    }

    /// <inheritdoc />
    public async Task<FinancialHistoryModel> GetHistoryAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var periods = await _financials.GetPeriodsAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        var segments = await _financials.GetSegmentsAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        return new FinancialHistoryModel(
            opportunityId,
            periods.Select(FinancialPeriodModel.From).ToArray(),
            segments.Select(ToModel).ToArray(),
            FinancialGrowthCalculator.Latest(periods));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<YearOverYearGrowth>> GetYearOverYearGrowthAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var periods = await _financials.GetPeriodsAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        return FinancialGrowthCalculator.Compute(periods);
    }

    private static SegmentPerformanceModel ToModel(SegmentPerformance segment) =>
        new(
            segment.SegmentName,
            segment.Revenue,
            segment.GrowthPercent,
            segment.KeyDrivers,
            segment.NarrativeSummary);
}
