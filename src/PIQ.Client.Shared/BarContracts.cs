namespace PIQ.Client.Shared;

/// <summary>
/// One recorded daily bar, as <c>GET /api/opportunities/{id}/bars</c> returns it (<c>WI-0099</c>). The fields are the
/// columns ingestion wrote; there is no adjusted close on the wire because the quote panel does not need one and the
/// platform does not fabricate a price.
/// </summary>
/// <param name="TradingDate">Session the bar belongs to.</param>
/// <param name="Open">Recorded opening price.</param>
/// <param name="High">Recorded intraday high.</param>
/// <param name="Low">Recorded intraday low.</param>
/// <param name="Close">Recorded closing price.</param>
/// <param name="Volume">Recorded shares traded.</param>
/// <param name="Dividend">
/// Dividend per share recorded for the session, and zero when none was recorded (<c>WAVE-4.1</c>, <c>WI-0239</c>). The
/// ingestion path has always written it; until this field existed no read served it, so the dividend discount model had
/// no input even where the fact was recorded.
/// </param>
public sealed record RecordedBar(
    DateTime TradingDate,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume,
    decimal Dividend = 0m);

/// <summary>
/// One point of the platform's moving-average line, as the read serves it (<c>WI-0102</c>). The value and its evidence
/// are the platform's: the window's first and last recorded session, how many sessions it spanned, and the digest of
/// exactly those closes (<c>DEC-078</c>). The client computes none of this (<c>DEC-035</c>).
/// </summary>
/// <param name="TradingDate">Recorded session the point is plotted on.</param>
/// <param name="Value">Mean of the window's recorded closes.</param>
/// <param name="WindowFirstSession">Recorded session of the oldest bar in the window.</param>
/// <param name="WindowLastSession">Recorded session of the newest bar in the window.</param>
/// <param name="WindowSessions">How many recorded sessions the window spanned.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the window's sessions and closes.</param>
public sealed record RecordedMovingAveragePoint(
    DateTime TradingDate,
    decimal Value,
    DateTime WindowFirstSession,
    DateTime WindowLastSession,
    int WindowSessions,
    string EvidenceFingerprint);

/// <summary>
/// The platform's moving-average section of the recorded-bars read (<c>WI-0102</c>, <c>DEC-081</c>): a named window, the
/// sessions it read, how many drawn sessions carry a point, the points themselves and, when the line is short or absent,
/// the platform's reason (<c>DEC-080</c>).
/// </summary>
/// <param name="Window">Number of recorded sessions each point averages.</param>
/// <param name="Label">The window's name as the platform reports it (<c>MA-50</c>) — the chart's label, not a client fact.</param>
/// <param name="SessionsRead">How many recorded sessions were read, including history the page does not draw.</param>
/// <param name="ComputablePoints">How many drawn sessions carry a point.</param>
/// <param name="Points">The computable points, oldest first.</param>
/// <param name="Note">Why the line is short or absent, or <c>null</c> when every drawn session carries a point.</param>
public sealed record RecordedMovingAverage(
    int Window,
    string Label,
    int SessionsRead,
    int ComputablePoints,
    IReadOnlyList<RecordedMovingAveragePoint> Points,
    string? Note);

/// <summary>
/// The recorded bar series of one opportunity together with the total it was taken from, the platform's own note
/// explaining an empty series, and the moving-average line the platform computed over the same bars
/// (<c>WI-0102</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedBars">Sessions recorded for the opportunity, ignoring the page limit.</param>
/// <param name="Bars">The recorded bars the page holds, oldest first.</param>
/// <param name="Note">The platform's reason the series is empty, or <c>null</c> when bars were returned.</param>
/// <param name="MovingAverage">The platform's moving-average section; <c>null</c> only when an older read served none.</param>
public sealed record OpportunityBarSeries(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedBars,
    IReadOnlyList<RecordedBar> Bars,
    string? Note,
    RecordedMovingAverage? MovingAverage = null);
