using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The recorded daily bar series of one opportunity (<c>WI-0099</c>): the sessions the platform actually ingested, and
/// how many of them it holds.
/// </summary>
/// <remarks>
/// This is a read projection over rows <c>TradeBars</c> already stores — it adds no column and no aggregate. The seven
/// MOIF dimensions read the same rows through <see cref="MoifScoringContext"/>; a panel that draws them draws what the
/// scoring read, rather than a second series assembled somewhere else.
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity the bars belong to.</param>
/// <param name="Symbol">Ticker the opportunities are filed under.</param>
/// <param name="TotalRecordedBars">How many sessions are recorded, ignoring the page limit that shaped <paramref name="Bars"/>.</param>
/// <param name="Bars">The recorded bars, oldest first, at most the number the caller asked for.</param>
public sealed record RecordedBarSeries(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedBars,
    IReadOnlyList<TradeBar> Bars);
