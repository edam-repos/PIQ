using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Financials;
using PIQ.Domain.Interfaces;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Financials;

/// <summary>
/// Proves the SEC EDGAR write path end to end (WI-0077): a company-facts payload enters through the platform's
/// single ingestion path, lands in SQL Server as reported statements, and comes back out of the read path with
/// growth the reader can check by hand. Until this suite existed, the mapping was proven in isolation and the read
/// path was proven against rows the test had appended itself — which is not the same claim.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SecFinancialIngestionTests : IClassFixture<PiqWebApplicationFactory>
{
    private const decimal PriorRevenue = 100_000_000_000m;
    private const decimal CurrentRevenue = 130_000_000_000m;

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence, ingestion and application wiring.</param>
    public SecFinancialIngestionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task CompanyFacts_ArriveThroughIngestion_AndAreReadBackWithDerivedFacts()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            var result = await CanonicalSeed.IngestCompanyFactsAsync(
                _factory,
                opportunityId,
                symbol,
                CurrentRevenue,
                PriorRevenue);

            // Two fiscal years were filed, so two periods must have been written by ingestion itself.
            Assert.Equal(2, result.CanonicalRowsInserted);
            Assert.Equal(opportunityId, result.OpportunityId);
            Assert.Empty(result.Warnings);

            using var scope = _factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IFinancialPerformanceRepository>();

            var periods = await repository.GetPeriodsAsync(opportunityId, CancellationToken.None);

            Assert.Equal(2, periods.Count);

            var latest = periods[^1];
            Assert.Equal(new DateTime(2025, 9, 27, 0, 0, 0, DateTimeKind.Utc), latest.PeriodEndDate);
            Assert.Equal(CurrentRevenue, latest.Revenue);
            Assert.Equal("2025", latest.FiscalYear);

            // Gross profit and COGS are derived by the reader from revenue and the filed gross profit.
            Assert.Equal(CurrentRevenue * 0.50m, latest.GrossProfit);
            Assert.Equal(CurrentRevenue - latest.GrossProfit, latest.COGS);
            Assert.Equal(50m, latest.GrossMarginPercent);

            // Free cash flow is operating cash flow less capex, both filed.
            Assert.Equal((CurrentRevenue * 0.28m) - 12_000_000m, latest.FreeCashFlow);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task CompanyFacts_FeedTheYearOverYearComparison()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            await CanonicalSeed.IngestCompanyFactsAsync(_factory, opportunityId, symbol, CurrentRevenue, PriorRevenue);

            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IFinancialPerformanceService>();

            var history = await service.GetHistoryAsync(opportunityId, CancellationToken.None);

            Assert.Equal(2, history.Periods.Count);

            var growth = history.LatestGrowth;
            Assert.NotNull(growth);
            Assert.True(growth!.HasComparison);
            Assert.Equal(new DateTime(2025, 9, 27, 0, 0, 0, DateTimeKind.Utc), growth.PeriodEndDate);
            Assert.Equal(new DateTime(2024, 9, 28, 0, 0, 0, DateTimeKind.Utc), growth.ComparisonPeriodEndDate);

            // 100 → 130 is 30 %, the gross margin moves 45 % → 50 %, and diluted EPS 4.00 → 5.00 is 25 %.
            Assert.Equal(30m, growth.RevenueGrowthPercent);
            Assert.Equal(5m, growth.GrossMarginChangePoints);
            Assert.Equal(25m, growth.EpsGrowthPercent);
            Assert.NotNull(growth.FreeCashFlowGrowthPercent);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ReIngestingTheSameCompanyFacts_WritesNothingNew()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            await CanonicalSeed.IngestCompanyFactsAsync(_factory, opportunityId, symbol, CurrentRevenue, PriorRevenue);

            // Re-delivery is normal: the collector refetches a window it has already seen. The fingerprint is what
            // makes that harmless, and this asserts the read path does not grow a duplicate history because of it.
            var replay = await CanonicalSeed.IngestCompanyFactsAsync(
                _factory,
                opportunityId,
                symbol,
                CurrentRevenue,
                PriorRevenue);

            Assert.Equal(0, replay.FactsRecorded);

            using var scope = _factory.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IFinancialPerformanceRepository>();

            var periods = await repository.GetPeriodsAsync(opportunityId, CancellationToken.None);

            Assert.Equal(2, periods.Count);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }
}
