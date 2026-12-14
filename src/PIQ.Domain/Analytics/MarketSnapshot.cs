using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The snapshot's price with the session it belongs to (<c>WAVE-5.2</c>, <c>WI-0298</c>): a recorded close and the date of the
/// session it closed, so the price a reader sees always says when it was true.
/// </summary>
/// <param name="Price">The recorded close.</param>
/// <param name="QuotedAt">The session that close belongs to, at midnight UTC.</param>
public readonly record struct MarketSnapshotPoint(decimal Price, DateTimeOffset QuotedAt);

/// <summary>
/// Decides what a batch of recorded bars does to the snapshot's price (<c>WAVE-5.2</c>, <c>WI-0298</c>,
/// <c>DEC-190</c>): the newest session in the batch, and only when it is newer than the session already recorded.
/// </summary>
/// <remarks>
/// <para>
/// <b>The price never moves backwards.</b> A backfill that re-delivers an old year must not overwrite the price a later session
/// already set; the rule compares sessions, not arrival order.
/// </para>
/// <para>
/// <b>A bar is a price only when it has one.</b> A zero or negative close is a hole in the record, not a quote, and it does not
/// fill the column.
/// </para>
/// </remarks>
public static class MarketSnapshotRule
{
    /// <summary>Chooses the point a batch contributes, or <c>null</c> when it moves the price nowhere.</summary>
    /// <param name="bars">The batch's recorded bars.</param>
    /// <param name="currentQuotedAt">The session the snapshot already carries, or <c>null</c> when it carries none.</param>
    /// <returns>The point to record, or <c>null</c> when the snapshot should be left alone.</returns>
    public static MarketSnapshotPoint? FromBars(IEnumerable<TradeBar> bars, DateTimeOffset? currentQuotedAt)
    {
        ArgumentNullException.ThrowIfNull(bars);

        var newest = bars
            .Where(bar => bar.Close > 0m)
            .OrderByDescending(bar => bar.TradingDate)
            .FirstOrDefault();

        if (newest is null)
        {
            return null;
        }

        var quotedAt = new DateTimeOffset(DateTime.SpecifyKind(newest.TradingDate.Date, DateTimeKind.Utc));

        if (currentQuotedAt is { } current && current >= quotedAt)
        {
            return null;
        }

        return new(newest.Close, quotedAt);
    }
}
