using PIQ.Application.Opportunities;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Opportunities;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Opportunities;

/// <summary>
/// Pins the tier-aware schedule (<c>WAVE-3.54</c>, <c>WI-0237</c>): the remaining calls go to the tickers that need them most, a ticker the
/// budget cannot reach is deferred rather than attempted, and the same rows always produce the same order.
/// </summary>
public sealed class FillSchedulePlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NeedComesBeforeTheAlphabet()
    {
        var schedule = FillSchedulePlanner.Plan(
            [Candidate("AAPL", Empty), Candidate("ZZZZ", Empty)],
            Decision(10),
            years: 5,
            Now);

        Assert.Equal(["AAPL", "ZZZZ"], schedule.Entries.Select(entry => entry.Symbol).ToArray());
    }

    [Fact]
    public void AnEmptyRecordIsFilledBeforeAFreshOne()
    {
        var fresh = Candidate("AAPL", Fresh);
        var empty = Candidate("MSFT", Empty);

        var schedule = FillSchedulePlanner.Plan([fresh, empty], Decision(10), years: 5, Now);

        Assert.Equal("MSFT", schedule.Entries[0].Symbol);
        Assert.True(schedule.Entries[0].Need > schedule.Entries[1].Need);
    }

    [Fact]
    public void TheBudgetRunsOutMidListAndTheRestIsDeferred()
    {
        var schedule = FillSchedulePlanner.Plan(
            [Candidate("AAA", Empty), Candidate("BBB", Empty), Candidate("CCC", Empty)],
            Decision(3),
            years: 5,
            Now);

        Assert.Single(schedule.Runs);
        Assert.Equal(2, schedule.Deferred.Count);
        Assert.Contains("renews", schedule.Deferred[0].Reason, StringComparison.Ordinal);
        Assert.Equal(3, schedule.PlannedCost);
    }

    [Fact]
    public void ASpentBudgetFillsNothingAndNamesTheRenewal()
    {
        var schedule = FillSchedulePlanner.Plan([Candidate("AAA", Empty)], Decision(0), years: 5, Now);

        Assert.Empty(schedule.Runs);
        Assert.Equal(0, schedule.PlannedCost);
        Assert.Contains("renews", schedule.Deferred.Single().Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AFreshTickerCostsNothingAndDoesNotStarveTheNext()
    {
        var schedule = FillSchedulePlanner.Plan(
            [Candidate("AAPL", Fresh), Candidate("MSFT", Empty)],
            Decision(1),
            years: 5,
            Now);

        Assert.Equal(0, schedule.Entries.Single(entry => entry.Symbol == "AAPL").Plan.PlannedCost);
        Assert.Equal(FillScheduleDecision.Run, schedule.Entries.Single(entry => entry.Symbol == "MSFT").Decision);
        Assert.Equal(1, schedule.PlannedCost);
    }

    [Fact]
    public void AFixtureIsExcludedAndConsumesNothing()
    {
        var fixture = new FillDataState(0, null, 0, 0, 0, 0, null, "the symbol is the platform's render fixture (DEC-118)");

        var schedule = FillSchedulePlanner.Plan(
            [Candidate("SMOKE-ZZ", fixture), Candidate("MSFT", Empty)],
            Decision(10),
            years: 5,
            Now);

        var excluded = schedule.Entries.Single(entry => entry.Symbol == "SMOKE-ZZ");
        Assert.Equal(FillScheduleDecision.Excluded, excluded.Decision);
        Assert.Equal(0, excluded.Plan.PlannedCost);
        Assert.Single(schedule.Excluded);
        Assert.Equal(7, schedule.PlannedCost);
    }

    [Fact]
    public void ASymbolTheProvidersCannotResolveIsExcludedWithItsReason()
    {
        var feed = new FillDataState(
            0, null, 0, 0, 0, 0, null,
            "the provider says the symbol does not resolve (\"does not list ticker\")");

        var schedule = FillSchedulePlanner.Plan([Candidate("SEC PRESS RELEASES", feed)], Decision(10), years: 5, Now);

        Assert.Equal(FillScheduleDecision.Excluded, schedule.Entries.Single().Decision);
        Assert.Contains("does not resolve", schedule.Excluded.Single().Reason, StringComparison.Ordinal);
        Assert.Empty(schedule.Runs);
        Assert.Equal(0, schedule.PlannedCost);
    }
    private static readonly FillDataState Empty = new(0, null, 0, 0, 0, 0, null);

    private static readonly FillDataState Fresh = new(
        BarCount: 1_300,
        NewestBarDate: Now.UtcDateTime.Date,
        StatementPeriods: 8,
        SegmentRows: 12,
        NewsRows: 20,
        FilingCount: 87,
        NewestFilingRecordedAt: Now.AddDays(-1));

    private static FillScheduleCandidate Candidate(string symbol, FillDataState state) =>
        new(Guid.NewGuid(), symbol, state);

    private static RefreshDecision Decision(int remaining)
    {
        var start = Now.AddDays(-1);
        var next = Now.AddDays(1);
        var policy = new RefreshPolicy(SubscriptionLevel.Developer, true, 10, 100, TimeSpan.FromHours(24));
        var day = new RefreshBudget(start, next, Used: Math.Max(0, 10 - remaining), Limit: 10);
        var month = new RefreshBudget(start, next, Used: 0, Limit: 100);

        return new RefreshDecision(remaining > 0, null, policy, day, month);
    }
}
