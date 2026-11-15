using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// Default <see cref="IPerformanceAttributionService"/> (WI-0027). The decomposition belongs to
/// <see cref="PerformanceAttributionCalculator"/>, a pure domain function; this service loads the recorded window,
/// records the result against the session it ends on, and re-attributes that session instead of appending a second
/// opinion when it is run again.
/// </summary>
/// <remarks>
/// An attribution is written only when the calculator could attribute one. A window too short to carry a return is
/// recorded nowhere, because a zero row would read as "the position returned nothing" — the one thing the platform
/// must never say about a window it never saw.
/// </remarks>
public sealed class PerformanceAttributionService : IPerformanceAttributionService
{
    private readonly IPerformanceAttributionRepository _attribution;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="attribution">Window reads and attribution writes.</param>
    /// <param name="timeProvider">Clock, used only when the window has no recorded session to measure to.</param>
    public PerformanceAttributionService(
        IPerformanceAttributionRepository attribution,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(attribution);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _attribution = attribution;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<PerformanceAttributionStateModel?> GetStateAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default)
    {
        var inputs = await _attribution
            .ReadInputsAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (inputs is null)
        {
            return null;
        }

        var history = await _attribution
            .GetHistoryAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        var models = history.Select(record => ToModel(record)).ToArray();

        return new PerformanceAttributionStateModel(
            opportunityId,
            inputs.Symbol,
            models.FirstOrDefault(),
            models);
    }

    /// <inheritdoc />
    public async Task<PerformanceAttributionOperationResult> AttributeAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var inputs = await _attribution
            .ReadInputsAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (inputs is null)
        {
            return new PerformanceAttributionOperationResult(PerformanceAttributionOutcome.NotFound, null, null);
        }

        var result = PerformanceAttributionCalculator.Compute(inputs.Bars, inputs.Contracts);

        if (!result.IsAttributable)
        {
            return new PerformanceAttributionOperationResult(
                PerformanceAttributionOutcome.NotAttributable,
                null,
                result.Rationale);
        }

        var measurementDate = MeasurementDate(inputs.Bars);
        var existing = await _attribution
            .FindAsync(opportunityId, measurementDate, cancellationToken)
            .ConfigureAwait(false);

        // One row per measurement date (the table's unique index says so): re-running the attribution for a session
        // replaces the numbers, because two attributions of one window would differ only by accident of timing.
        var record = existing ?? new PerformanceRecord { MeasurementDate = measurementDate };

        record.Strategy = result.Strategy.ToString();
        record.CapitalGainReturn = result.CapitalGainReturn;
        record.PremiumIncomeReturn = result.PremiumIncomeReturn;
        record.DividendReturn = result.DividendReturn;
        record.TotalReturn = result.TotalReturn;
        record.SharpeRatio = result.SharpeRatio;
        record.MaxDrawdown = result.MaxDrawdown;

        if (existing is null)
        {
            _attribution.Add(opportunityId, record);
        }

        await _attribution.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new PerformanceAttributionOperationResult(
            PerformanceAttributionOutcome.Attributed,
            ToModel(record, result),
            null);
    }

    private DateTime MeasurementDate(IReadOnlyList<TradeBar> bars)
    {
        var latest = bars
            .Where(bar => bar.Close > 0m)
            .Select(bar => (DateTime?)bar.TradingDate)
            .Max();

        // The calculator refuses a window with no usable close, so this fallback is unreachable through the service;
        // it exists so the method cannot throw if the two ever disagree.
        return latest ?? _timeProvider.GetUtcNow().UtcDateTime;
    }

    private static PerformanceAttributionModel ToModel(
        PerformanceRecord record,
        PIQ.Domain.Analytics.PerformanceAttributionResult? result = null) =>
        new(
            record.MeasurementDate,
            result?.Strategy ?? ParseStrategy(record.Strategy),
            record.CapitalGainReturn,
            record.PremiumIncomeReturn,
            record.DividendReturn,
            record.TotalReturn,
            record.SharpeRatio,
            record.MaxDrawdown,
            ComponentsReconcile(record),
            result?.Rationale ?? "Recorded attribution.",
            result?.Evidence ?? []);

    private static PositionStrategy ParseStrategy(string? recorded) =>
        Enum.TryParse<PositionStrategy>(recorded, ignoreCase: true, out var strategy)
            ? strategy
            : PositionStrategy.Equity;

    private static bool ComponentsReconcile(PerformanceRecord record) =>
        Math.Abs(record.TotalReturn - (record.CapitalGainReturn + record.PremiumIncomeReturn + record.DividendReturn))
        <= PerformanceAttributionCalculator.ReconciliationTolerancePercent;
}
