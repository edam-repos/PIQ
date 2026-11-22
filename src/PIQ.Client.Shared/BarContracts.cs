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
public sealed record RecordedBar(
    DateTime TradingDate,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume);

/// <summary>
/// The recorded bar series of one opportunity together with the total it was taken from and, when it is empty, the
/// platform's own note explaining that no session is recorded.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedBars">Sessions recorded for the opportunity, ignoring the page limit.</param>
/// <param name="Bars">The recorded bars the page holds, oldest first.</param>
/// <param name="Note">The platform's reason the series is empty, or <c>null</c> when bars were returned.</param>
public sealed record OpportunityBarSeries(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedBars,
    IReadOnlyList<RecordedBar> Bars,
    string? Note);
