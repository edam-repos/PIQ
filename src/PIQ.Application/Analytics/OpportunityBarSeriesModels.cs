namespace PIQ.Application.Analytics;

/// <summary>
/// One recorded daily bar as the API reports it (<c>WI-0099</c>). The fields are the columns the ingestion path wrote;
/// nothing here is derived, smoothed or adjusted on the way out.
/// </summary>
/// <param name="TradingDate">Session the bar belongs to.</param>
/// <param name="Open">Recorded opening price.</param>
/// <param name="High">Recorded intraday high.</param>
/// <param name="Low">Recorded intraday low.</param>
/// <param name="Close">Recorded closing price.</param>
/// <param name="Volume">Recorded shares traded.</param>
public sealed record RecordedBarModel(
    DateTime TradingDate,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume);

/// <summary>
/// The recorded bar series of one opportunity as the API serves it, with the total the page was taken from so a reader
/// can tell a short history from a truncated one.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedBars">Sessions recorded for the opportunity, ignoring the page limit.</param>
/// <param name="Bars">The recorded bars, oldest first.</param>
/// <param name="Note">Why the series is empty, when it is; <c>null</c> when bars were returned.</param>
public sealed record OpportunityBarSeriesModel(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedBars,
    IReadOnlyList<RecordedBarModel> Bars,
    string? Note);
