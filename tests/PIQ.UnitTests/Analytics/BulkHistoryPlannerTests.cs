using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-5.2</c> (<c>WI-0297</c>): the bulk history plan — one window per ticker-year, the current year ending today, the
/// request count stated before anything is spent, and the year span clamped.
/// </summary>
public sealed class BulkHistoryPlannerTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void ThePlanIsOneWindowPerTickerPerYearOldestFirst()
    {
        var plan = BulkHistoryPlanner.Plan(
            [ (Guid.Parse("11111111-1111-1111-1111-111111111111"), "AAA"), (Guid.Parse("22222222-2222-2222-2222-222222222222"), "BBB") ],
            3,
            Today);

        Assert.Equal(6, plan.Requests);
        Assert.Equal(2, plan.Tickers);
        Assert.Equal(3, plan.Years);
        Assert.Equal(new[] { "AAA", "AAA", "AAA", "BBB", "BBB", "BBB" }, plan.Windows.Select(window => window.Symbol).ToArray());
        Assert.Equal(new[] { 2024, 2025, 2026, 2024, 2025, 2026 }, plan.Windows.Select(window => window.Year).ToArray());

        // The oldest year starts on 1 January; the current year ends today, not on 31 December.
        Assert.Equal(new DateOnly(2024, 1, 1), plan.Windows[0].From);
        Assert.Equal(new DateOnly(2024, 12, 31), plan.Windows[0].To);
        Assert.Equal(new DateOnly(2026, 1, 1), plan.Windows[2].From);
        Assert.Equal(Today, plan.Windows[2].To);
    }

    [Fact]
    public void TheYearSpanIsClampedToTheDefaultAndTheCeiling()
    {
        var tickers = new[] { (Guid.Empty, "AAA") };

        Assert.Equal(10, BulkHistoryPlanner.Plan(tickers, 0, Today).Years);
        Assert.Equal(10, BulkHistoryPlanner.Plan(tickers, -3, Today).Years);
        Assert.Equal(15, BulkHistoryPlanner.Plan(tickers, 99, Today).Years);
    }

    [Fact]
    public void NoTrackedTickerIsAPlanOfNothingAndSaysSo()
    {
        var plan = BulkHistoryPlanner.Plan([], 10, Today);

        Assert.True(plan.IsEmpty);
        Assert.Equal(0, plan.Requests);
        Assert.Contains("would make no request", BulkHistoryPlanner.Describe(plan), StringComparison.Ordinal);
    }

    [Fact]
    public void APlanWithTickersStatesItsCostInOneSentence()
    {
        var plan = BulkHistoryPlanner.Plan([(Guid.Empty, "AAA")], 2, Today);
        var sentence = BulkHistoryPlanner.Describe(plan);

        Assert.Contains("2 request(s)", sentence, StringComparison.Ordinal);
        Assert.Contains("1 tracked ticker(s)", sentence, StringComparison.Ordinal);
        Assert.Contains("2 calendar year(s)", sentence, StringComparison.Ordinal);
        Assert.Contains("one request per ticker-year", sentence, StringComparison.Ordinal);
    }
}
