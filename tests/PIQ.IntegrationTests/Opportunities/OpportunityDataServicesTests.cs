using System.Net;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Financials;
using PIQ.Application.Opportunities;
using PIQ.Domain.Interfaces;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves WI-0019 and WI-0020 against the real system of record: the canonical repository answers filtered,
/// paged queries; the detail view assembles the aggregate; and growth compares a period with the same fiscal
/// quarter a year earlier. Nothing here is asserted from a stub — every number comes back out of SQL Server
/// through the repository the API uses.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityDataServicesTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityDataServicesTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ListAsync_ReturnsTheIngestedOpportunity_AndCountsWhatTheFilterMatched()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 190.0m);

            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IOpportunityQueryService>();

            var page = await service.ListAsync(
                new OpportunityQueryFilter(symbol, null, null, 0, 10),
                CancellationToken.None);

            var summary = Assert.Single(page.Items);
            Assert.Equal(opportunityId, summary.OpportunityId);
            Assert.Equal(symbol, summary.Symbol);
            Assert.Equal(1, page.TotalCount);
            Assert.Equal(0, page.Skip);

            // A filter that matches nothing must report zero rather than the whole table.
            var empty = await service.ListAsync(
                new OpportunityQueryFilter("ZZ" + symbol, null, null, 0, 10),
                CancellationToken.None);

            Assert.Empty(empty.Items);
            Assert.Equal(0, empty.TotalCount);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task GetAsync_ReturnsTheCanonicalDetail()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 191.5m);

            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IOpportunityQueryService>();

            var detail = await service.GetAsync(opportunityId, CancellationToken.None);

            Assert.NotNull(detail);
            Assert.Equal(symbol, detail!.Summary.Symbol);
            Assert.Equal(opportunityId, detail.Summary.OpportunityId);
            Assert.NotNull(detail.Industry);
            Assert.NotNull(detail.Company);
            Assert.NotNull(detail.Metrics);

            // The thesis row is created by ingestion itself (thesis engine WAVE-1.3 reads, it does not create).
            Assert.NotNull(detail.Summary.Thesis);

            Assert.Null(await service.GetAsync(Guid.NewGuid(), CancellationToken.None));
            Assert.Null(await service.GetBySymbolAsync("ZZ" + symbol, CancellationToken.None));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task FinancialHistory_ReportsSegmentsAndYearOverYearGrowth()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            await CanonicalSeed.AddFinancialsAsync(
                _factory,
                opportunityId,
                CanonicalSeed.Period(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1_000m, 40m, 2m, 100m),
                CanonicalSeed.Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1_300m, 45m, 2.5m, 130m));

            using var scope = _factory.Services.CreateScope();
            var financials = scope.ServiceProvider.GetRequiredService<IFinancialPerformanceService>();

            var history = await financials.GetHistoryAsync(opportunityId, CancellationToken.None);

            Assert.Equal(opportunityId, history.OpportunityId);
            Assert.Equal(2, history.Periods.Count);
            Assert.Equal(new DateTime(2024, 12, 31, 0, 0, 0, DateTimeKind.Utc), history.Periods[0].PeriodEndDate);

            var segment = Assert.Single(history.Segments);
            Assert.Equal("Cloud", segment.SegmentName);
            Assert.Equal(900_000_000m, segment.Revenue);
            Assert.Equal(22.5m, segment.GrowthPercent);

            Assert.NotNull(history.LatestGrowth);
            Assert.True(history.LatestGrowth!.HasComparison);
            Assert.Equal(30m, history.LatestGrowth.RevenueGrowthPercent);
            Assert.Equal(5m, history.LatestGrowth.GrossMarginChangePoints);
            Assert.Equal(25m, history.LatestGrowth.EpsGrowthPercent);
            Assert.Equal(30m, history.LatestGrowth.FreeCashFlowGrowthPercent);

            var growth = await financials.GetYearOverYearGrowthAsync(opportunityId, CancellationToken.None);
            Assert.Equal(2, growth.Count);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task Repository_RejectsAnUnknownOpportunity_ByReturningNullRatherThanEmptyRows()
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOpportunityRepository>();

        Assert.Null(await repository.FindByIdAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.Null(await repository.FindBySymbolAsync("P13NOSUCH", CancellationToken.None));
        Assert.Null(await repository.GetMarketStatisticsAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task OpportunityEndpoints_ServeTheCanonicalRepository_OverHttp()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var list = await client.GetAsync($"/api/opportunities?symbol={symbol}");
            Assert.Equal(HttpStatusCode.OK, list.StatusCode);

            var detail = await client.GetAsync($"/api/opportunities/{opportunityId}");
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

            var financials = await client.GetAsync($"/api/opportunities/{opportunityId}/financials");
            Assert.Equal(HttpStatusCode.OK, financials.StatusCode);

            var missing = await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }
}


