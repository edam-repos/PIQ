using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Opportunities;
using PIQ.Application.Scheduling;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Pins the scheduled refresh (<c>WAVE-3.31</c>, <c>WI-0213</c>, <c>DEC-156</c>): the cadence a tier prescribes becomes a cron
/// the scheduler can register, the job refreshes every tracked ticker in order, and a spent budget stops the run before a
/// provider is asked rather than after.
/// </summary>
public sealed class TierRefreshJobTests
{
    [Fact]
    public void ACadenceBecomesACronTheSchedulerCanRegister()
    {
        Assert.Equal("0 6 * * *", RefreshCadence.Cron(TimeSpan.FromHours(24)));
        Assert.Equal("0 */12 * * *", RefreshCadence.Cron(TimeSpan.FromHours(12)));
        Assert.Equal("0 */6 * * *", RefreshCadence.Cron(TimeSpan.FromHours(6)));
        Assert.Equal("0 */1 * * *", RefreshCadence.Cron(TimeSpan.FromHours(1)));
        Assert.Equal("*/15 * * * *", RefreshCadence.Cron(TimeSpan.FromMinutes(15)));
        Assert.Equal("*/5 * * * *", RefreshCadence.Cron(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task TheRunRefreshesEveryTrackedTickerAndSumsWhatEachWrote()
    {
        var reader = new StubTickerReader(("ticker-a", Guid.NewGuid()), ("ticker-b", Guid.NewGuid()));
        var refresh = new StubRefreshService((_, _) => Result("TICKER", profile: 1, statistics: 1, bars: 2));
        var job = CreateJob(reader, refresh, new StubPolicy(allowance: 10));

        var result = await job.RunAsync();

        Assert.Equal(2, result.Tickers);
        Assert.Equal(2, result.Refreshed);
        Assert.Equal(8, result.Rows);
        Assert.Empty(result.Failures);
        Assert.Equal(2, refresh.Calls);
        Assert.All(refresh.Actors, actor => Assert.Equal(TierRefreshJob.JobId, actor));
    }

    [Fact]
    public async Task ASpentBudgetStopsTheRunBeforeAProviderIsAsked()
    {
        var reader = new StubTickerReader(("ticker-a", Guid.NewGuid()), ("ticker-b", Guid.NewGuid()));
        var refresh = new StubRefreshService((_, _) => Result("TICKER", profile: 1));
        var job = CreateJob(reader, refresh, new StubPolicy(allowance: 1, reason: "The Developer tier allows 10 refresh calls a day."));

        var result = await job.RunAsync();

        Assert.Equal(1, result.Refreshed);
        Assert.Single(result.Failures);
        Assert.Contains("Developer tier", result.Failures[0], StringComparison.Ordinal);
        Assert.Equal(1, refresh.Calls);
    }

    private static TierRefreshJob CreateJob(ITrackedTickerReader reader, IOpportunityRefreshService refresh, IRefreshPolicy policy) =>
        new(reader, refresh, policy, TimeProvider.System, NullLogger<TierRefreshJob>.Instance);

    private static OpportunityRefreshResult Result(string symbol, int profile = 0, int statistics = 0, int bars = 0, int statements = 0, int segments = 0, int news = 0) =>
        new(Guid.NewGuid(), symbol, profile, statistics, bars, statements, segments, news, []);

    private sealed class StubTickerReader(params (string Symbol, Guid OpportunityId)[] tickers) : ITrackedTickerReader
    {
        public Task<IReadOnlyList<TrackedTicker>> ReadTickersAsync(CancellationToken cancellationToken = default, Guid? groupId = null) =>
            Task.FromResult<IReadOnlyList<TrackedTicker>>(
                tickers.Select(ticker => new TrackedTicker(ticker.OpportunityId, ticker.Symbol)).ToArray());
    }

    private sealed class StubRefreshService(Func<Guid, string, OpportunityRefreshResult> answer) : IOpportunityRefreshService
    {
        public int Calls { get; private set; }

        public List<string> Actors { get; } = [];

        public Task<OpportunityRefreshResult?> RefreshAsync(Guid opportunityId, string actor, CancellationToken cancellationToken = default)
        {
            Calls++;
            Actors.Add(actor);

            return Task.FromResult<OpportunityRefreshResult?>(answer(opportunityId, actor) with { OpportunityId = opportunityId });
        }

        public Task<FilingsRefreshResult?> RefreshFilingsAsync(Guid opportunityId, string actor, CancellationToken cancellationToken = default) =>
            Task.FromResult<FilingsRefreshResult?>(new FilingsRefreshResult(opportunityId, "TICKER", 0, []));
    }

    private sealed class StubPolicy(int allowance, string? reason = null) : IRefreshPolicy
    {
        private int _spent;

        public RefreshPolicy Current { get; } = new(SubscriptionLevel.Developer, false, 10, 100, TimeSpan.FromHours(24));

        public Task<RefreshDecision> DecideAsync(int calls, CancellationToken cancellationToken = default)
        {
            var allowed = _spent < allowance;

            if (allowed)
            {
                _spent++;
            }

            var start = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);
            var day = new RefreshBudget(start, start.AddDays(1), _spent, Current.CallsPerDay);
            var month = new RefreshBudget(start, start.AddMonths(1), _spent, Current.CallsPerMonth);

            return Task.FromResult(new RefreshDecision(
                allowed,
                allowed ? null : reason ?? "the refresh budget is spent.",
                Current,
                day,
                month));
        }
    }
}
