namespace PIQ.Application.Analytics;

/// <summary>
/// One point of the platform's moving-average line as the API serves it (<c>WI-0102</c>), with the evidence it was
/// computed from: the window's first and last recorded session, how many sessions it spanned, and the digest of those
/// closes (<c>DEC-078</c>, <c>DEC-039</c>).
/// </summary>
/// <param name="TradingDate">Recorded session the point is plotted on.</param>
/// <param name="Value">Mean of the window's recorded closes, rounded to four decimal places.</param>
/// <param name="WindowFirstSession">Recorded session of the oldest bar in the window.</param>
/// <param name="WindowLastSession">Recorded session of the newest bar in the window.</param>
/// <param name="WindowSessions">How many recorded sessions the window spanned.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the window's sessions and closes.</param>
public sealed record RecordedMovingAveragePointModel(
    DateTime TradingDate,
    decimal Value,
    DateTime WindowFirstSession,
    DateTime WindowLastSession,
    int WindowSessions,
    string EvidenceFingerprint);

/// <summary>
/// The moving-average section of the recorded-bars read (<c>WI-0102</c>, <c>DEC-081</c>): a named window, the sessions it
/// read, how many points it could compute, the points themselves and, when the line is short or absent, the reason.
/// </summary>
/// <param name="Window">Number of recorded sessions each point averages.</param>
/// <param name="Label">The window's name as the platform reports it (<c>MA-50</c>).</param>
/// <param name="SessionsRead">How many recorded sessions were read to fill the window — including the history the drawn
/// page does not show.</param>
/// <param name="ComputablePoints">How many drawn sessions carry a point.</param>
/// <param name="Points">The computable points, oldest first.</param>
/// <param name="Note">Why the line is short or absent, or <c>null</c> when every drawn session carries a point.</param>
public sealed record RecordedMovingAverageModel(
    int Window,
    string Label,
    int SessionsRead,
    int ComputablePoints,
    IReadOnlyList<RecordedMovingAveragePointModel> Points,
    string? Note);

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
/// <param name="Dividend">
/// Dividend per share recorded for the session, and zero when none was recorded (<c>WAVE-4.1</c>, <c>WI-0239</c>). The
/// ingestion path writes this column; before this field the served series dropped it, so the dividend discount model had
/// no input even where the fact was recorded.
/// </param>
public sealed record RecordedBarModel(
    DateTime TradingDate,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume,
    decimal Dividend = 0m);

/// <summary>
/// The recorded bar series of one opportunity as the API serves it, with the total the page was taken from so a reader
/// can tell a short history from a truncated one, and the platform's moving-average line over those bars
/// (<c>WI-0102</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedBars">Sessions recorded for the opportunity, ignoring the page limit.</param>
/// <param name="Bars">The recorded bars, oldest first.</param>
/// <param name="Note">Why the series is empty, when it is; <c>null</c> when bars were returned.</param>
/// <param name="MovingAverage">The platform's moving-average section; never <c>null</c> on a served series.</param>
public sealed record OpportunityBarSeriesModel(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedBars,
    IReadOnlyList<RecordedBarModel> Bars,
    string? Note,
    RecordedMovingAverageModel? MovingAverage = null);
