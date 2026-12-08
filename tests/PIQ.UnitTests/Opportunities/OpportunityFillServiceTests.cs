using PIQ.Application.Opportunities;

namespace PIQ.UnitTests.Opportunities;

/// <summary>
/// Pins the fill report (<c>WAVE-3.51</c>, <c>WI-0233</c>): one action runs the refresh, the history and the filing capture, and reports
/// each step with its own refusals rather than hiding them in a summary.
/// </summary>
public sealed class OpportunityFillServiceTests
{
    [Fact]
    public async Task TheFillRunsEveryStepAndReportsEachOne()
    {
        var refresh = new StubRefresh(
            new OpportunityRefreshResult(Guid.NewGuid(), "AMZN", 1, 1, 2, 75, 3, 20, ["the snapshot was refused"]),
            new FilingsRefreshResult(Guid.NewGuid(), "AMZN", 87, []));
        var backfill = new StubBackfill(new BarBackfillResult(Guid.NewGuid(), "AMZN", 5, 1173, [], []));
        var service = new OpportunityFillService(refresh, backfill);

        var report = await service.FillAsync(Guid.NewGuid(), "pm", 5);

        Assert.NotNull(report);
        Assert.Equal("AMZN", report!.Symbol);
        Assert.Equal(3, report.Steps.Count);

        Assert.Equal(102, report.Steps[0].Rows);
        Assert.Contains("the snapshot was refused", report.Steps[0].Refused);

        Assert.Equal(1173, report.Steps[1].Rows);
        Assert.Equal(87, report.Steps[2].Rows);
        Assert.Equal(102 + 1173 + 87, report.RowsWritten);
    }

    [Fact]
    public async Task AnUnknownOpportunityIsNotFoundRatherThanAnEmptyReport()
    {
        var service = new OpportunityFillService(new StubRefresh(null, null), new StubBackfill(null));

        Assert.Null(await service.FillAsync(Guid.NewGuid(), "pm", 5));
    }

    private sealed class StubRefresh(OpportunityRefreshResult? refreshed, FilingsRefreshResult? filings) : IOpportunityRefreshService
    {
        public Task<OpportunityRefreshResult?> RefreshAsync(Guid opportunityId, string actor, CancellationToken cancellationToken = default) =>
            Task.FromResult(refreshed);

        public Task<FilingsRefreshResult?> RefreshFilingsAsync(Guid opportunityId, string actor, CancellationToken cancellationToken = default) =>
            Task.FromResult(filings);
    }

    private sealed class StubBackfill(BarBackfillResult? bars) : IBarBackfillService
    {
        public Task<BarBackfillResult?> BackfillAsync(Guid opportunityId, int years, string actor, CancellationToken cancellationToken = default) =>
            Task.FromResult(bars);
    }
}
