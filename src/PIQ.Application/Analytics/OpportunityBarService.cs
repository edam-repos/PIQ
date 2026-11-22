using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// The quote and volume panel's read model (<c>WI-0099</c>): the recorded daily bars of one opportunity, projected for
/// the client without deriving a single number.
/// </summary>
public interface IOpportunityBarService
{
    /// <summary>Reads the most recent recorded bars of one opportunity, oldest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum number of sessions to return, counted back from the latest.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The series, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityBarSeriesModel?> GetAsync(
        Guid opportunityId,
        int take = OpportunityBarService.DefaultPageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Projects the recorded bars of one opportunity (<c>WI-0099</c>). It reads
/// <see cref="IOpportunityBarRepository"/> and does nothing else: the bars are the sessions ingestion wrote, and an
/// opportunity with none is reported as an empty series with the reason, never as an error and never as a zero price.
/// </summary>
public sealed class OpportunityBarService : IOpportunityBarService
{
    /// <summary>Sessions returned when the caller does not ask for a specific window.</summary>
    public const int DefaultPageSize = 250;

    /// <summary>
    /// What an empty series says. A missing series is a fact about the record — the market-data ingestion path writes
    /// one row per session — rather than a failure of the read, and the panel shows this sentence instead of an axis.
    /// </summary>
    public const string NoBarsRecordedNote =
        "No daily bar is recorded for this opportunity. The market-data ingestion path writes one row per session; " +
        "an empty series is a recorded absence, not a failure of this read.";

    private readonly IOpportunityBarRepository _bars;

    /// <summary>Creates the service.</summary>
    /// <param name="bars">Recorded bar series reader.</param>
    public OpportunityBarService(IOpportunityBarRepository bars)
    {
        ArgumentNullException.ThrowIfNull(bars);
        _bars = bars;
    }

    /// <inheritdoc />
    public async Task<OpportunityBarSeriesModel?> GetAsync(
        Guid opportunityId,
        int take = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var series = await _bars
            .ReadRecentAsync(opportunityId, take, cancellationToken)
            .ConfigureAwait(false);

        if (series is null)
        {
            return null;
        }

        return new OpportunityBarSeriesModel(
            series.OpportunityId,
            series.Symbol,
            series.TotalRecordedBars,
            series.Bars.Select(Map).ToArray(),
            series.Bars.Count == 0 ? NoBarsRecordedNote : null);
    }

    private static RecordedBarModel Map(TradeBar bar) => new(
        bar.TradingDate,
        bar.Open,
        bar.High,
        bar.Low,
        bar.Close,
        bar.Volume);
}
