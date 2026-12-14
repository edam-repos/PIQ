using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-5.2</c> (<c>WI-0298</c>, <c>DEC-190</c>): the snapshot's price comes from the newest recorded session, never moves
/// backwards on a backfill, and is absent when no session carries a price.
/// </summary>
public sealed class MarketSnapshotRuleTests
{
    [Fact]
    public void TheNewestSessionInTheBatchWins()
    {
        var point = MarketSnapshotRule.FromBars(
            [Bar(new DateTime(2026, 1, 5), 400m), Bar(new DateTime(2025, 12, 1), 300m)],
            currentQuotedAt: null);

        Assert.NotNull(point);
        Assert.Equal(400m, point!.Value.Price);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero), point.Value.QuotedAt);
    }

    [Fact]
    public void AnOlderBatchDoesNotMoveThePriceBackwards()
    {
        var point = MarketSnapshotRule.FromBars(
            [Bar(new DateTime(2025, 12, 1), 300m)],
            new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

        Assert.Null(point);
    }

    [Fact]
    public void TheSameSessionIsNotARefresh()
    {
        var point = MarketSnapshotRule.FromBars(
            [Bar(new DateTime(2026, 1, 5), 401m)],
            new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));

        Assert.Null(point);
    }

    [Fact]
    public void ABarWithoutAPositiveCloseIsNotAPrice()
    {
        Assert.Null(MarketSnapshotRule.FromBars([Bar(new DateTime(2026, 1, 5), 0m)], null));
        Assert.Null(MarketSnapshotRule.FromBars([Bar(new DateTime(2026, 1, 5), -5m)], null));

        var point = MarketSnapshotRule.FromBars(
            [Bar(new DateTime(2026, 1, 5), 0m), Bar(new DateTime(2025, 12, 1), 300m)],
            null);

        Assert.Equal(300m, point!.Value.Price);
    }

    [Fact]
    public void NoBarsLeaveTheSnapshotAlone()
    {
        Assert.Null(MarketSnapshotRule.FromBars([], null));
    }

    private static TradeBar Bar(DateTime session, decimal close) =>
        new()
        {
            TradingDate = session,
            Open = close,
            High = close,
            Low = close,
            Close = close,
            AdjustedClose = close,
            Volume = 1_000_000,
        };
}
