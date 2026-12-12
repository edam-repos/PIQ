using System.Globalization;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// The quote and volume panel's read model (<c>WI-0099</c>): the recorded daily bars of one opportunity, projected for
/// the client without deriving a single number in it, together with the moving-average series the platform computes
/// over those same bars (<c>WI-0102</c>, <c>DEC-078</c>).
/// </summary>
public interface IOpportunityBarService
{
    /// <summary>Reads the most recent recorded bars of one opportunity, oldest first, with its moving-average line.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum number of sessions to return, counted back from the latest.</param>
    /// <param name="movingAverageWindow">Window the line averages; clamped into the platform's bounds (<c>DEC-079</c>).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The series, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityBarSeriesModel?> GetAsync(
        Guid opportunityId,
        int take = OpportunityBarService.DefaultPageSize,
        int movingAverageWindow = MovingAverageWindows.Default,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Projects the recorded bars of one opportunity (<c>WI-0099</c>) and the platform's moving average over them
/// (<c>WI-0102</c>). It reads <see cref="IOpportunityBarRepository"/> and the pure
/// <see cref="MovingAverageSeriesCalculator"/>; the bars are the sessions ingestion wrote, and an opportunity with none
/// is reported as an empty series with the reason, never as an error and never as a zero price.
/// </summary>
public sealed class OpportunityBarService : IOpportunityBarService
{
    /// <summary>Sessions returned when the caller does not ask for a specific window.</summary>
    public const int DefaultPageSize = 250;

    /// <summary>
    /// Upper bound on a requested page, so a caller cannot ask the host to materialise an unbounded history. The
    /// repository applies the same ceiling; this copy lets the service size the moving-average read before asking.
    /// </summary>
    public const int MaximumPageSize = 2000;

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
        int movingAverageWindow = MovingAverageWindows.Default,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(take, 1, MaximumPageSize);
        var window = MovingAverageWindows.Clamp(movingAverageWindow);

        // A moving average needs window - 1 sessions the drawn page does not show: the oldest drawn session has no
        // predecessor inside the page. Read that much extra history, then draw only the requested page (trap 1,
        // DEC-080). The repository clamps the request to its own ceiling; when the ceiling wins, the line simply
        // starts later than the page and the note says so.
        var readSize = pageSize + window - 1;

        var series = await _bars
            .ReadRecentAsync(opportunityId, readSize, cancellationToken)
            .ConfigureAwait(false);

        if (series is null)
        {
            return null;
        }

        var bars = series.Bars;
        var page = bars.Count <= pageSize
            ? bars
            : bars.Skip(bars.Count - pageSize).ToArray();

        var calculated = MovingAverageSeriesCalculator.Compute(
            new RecordedBarSeries(series.OpportunityId, series.Symbol, series.TotalRecordedBars, bars),
            window);

        var pageFirstSession = page.Count == 0 ? (DateTime?)null : page[0].TradingDate;

        var points = calculated.Points
            .Where(point => pageFirstSession is null || point.TradingDate >= pageFirstSession.Value)
            .Select(point => new RecordedMovingAveragePointModel(
                point.TradingDate,
                point.Value,
                point.WindowFirstSession,
                point.WindowLastSession,
                point.WindowSessions,
                point.EvidenceFingerprint))
            .ToArray();

        return new OpportunityBarSeriesModel(
            series.OpportunityId,
            series.Symbol,
            series.TotalRecordedBars,
            page.Select(Map).ToArray(),
            page.Count == 0 ? NoBarsRecordedNote : null,
            new RecordedMovingAverageModel(
                calculated.Window,
                calculated.Label,
                calculated.SessionsRead,
                points.Length,
                points,
                Note(calculated, points.Length, page.Count)));
    }

    /// <summary>
    /// The reason the served line is short or absent. Three cases are distinguished so a reader can tell them apart
    /// (<c>DEC-080</c>): no session is recorded at all, too few sessions are recorded for a point, or the read could not
    /// reach far enough back for every drawn session to have a full window.
    /// </summary>
    private static string? Note(RecordedMovingAverageSeries calculated, int servedPoints, int drawnSessions)
    {
        if (drawnSessions == 0)
        {
            // The series' own Note explains the empty read; a second sentence about a line over no session would be noise.
            return calculated.Note;
        }

        if (calculated.Points.Count == 0)
        {
            return calculated.Note;
        }

        if (servedPoints == drawnSessions)
        {
            return null;
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{servedPoints} of the {drawnSessions} drawn sessions carry a {calculated.Label} point: the line starts at the first recorded session with {calculated.Window} recorded closes behind it.");
    }

    private static RecordedBarModel Map(TradeBar bar) => new(
        bar.TradingDate,
        bar.Open,
        bar.High,
        bar.Low,
        bar.Close,
        bar.Volume,
        bar.Dividend);
}
