using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Connectors;

/// <summary>
/// Proves <c>WI-0276</c> against the real system of record: a redelivery of a statement whose canonical row already
/// exists is still <b>re-applied</b>, so a column the model gained since the row was written is filled — while the
/// provenance ledger still records the fact once, and a redelivery with nothing to fill writes nothing.
/// </summary>
/// <remarks>
/// The scenario is the one measured in production: rows written before <c>WAVE-4.2</c> carry <c>null</c> in the seven
/// balance-sheet columns, and re-reading the same payload used to be skipped on the fingerprint alone, leaving them null
/// for ever. The suite reproduces it by nulling the columns on a row whose fact is already recorded.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class StatementBackfillTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly DateTime PeriodEnd = new(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public StatementBackfillTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ReReadingARecordedStatementFillsTheFactsTheModelGained()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            var first = await CanonicalSeed.IngestBalanceSheetFactsAsync(
                _factory, opportunityId, symbol, PeriodEnd, 4_000m, 2_500m, 900m, 300m, 80m, 7.5m);

            Assert.True(first.CanonicalRowsInserted + first.CanonicalRowsUpdated >= 1);
            Assert.Equal(4_000m, await AssetsAsync(opportunityId));

            // The row as it would have been written before the model carried the columns.
            await ClearFactsAsync(opportunityId);
            Assert.Null(await AssetsAsync(opportunityId));

            var second = await CanonicalSeed.IngestBalanceSheetFactsAsync(
                _factory, opportunityId, symbol, PeriodEnd, 4_000m, 2_500m, 900m, 300m, 80m, 7.5m);

            // The fact is not recorded twice — the ledger keeps one row — but the aggregate it already had is re-applied,
            // which is what fills the columns the model gained.
            Assert.Equal(0, second.FactsRecorded);
            Assert.True(second.CanonicalRowsUpdated >= 1);
            Assert.Equal(4_000m, await AssetsAsync(opportunityId));

            var period = await PeriodAsync(opportunityId);
            Assert.Equal(2_500m, period.TotalLiabilities);
            Assert.Equal(900m, period.TotalDebt);
            Assert.Equal(300m, period.CashAndEquivalents);
            Assert.Equal(80m, period.DepreciationAndAmortization);
            Assert.Equal(7.5m, period.SharesOutstanding);

            // Nothing left to fill: the same redelivery writes nothing, which is the idempotency DEC-033 still claims.
            var third = await CanonicalSeed.IngestBalanceSheetFactsAsync(
                _factory, opportunityId, symbol, PeriodEnd, 4_000m, 2_500m, 900m, 300m, 80m, 7.5m);

            Assert.Equal(0, third.CanonicalRowsUpdated);
            Assert.Equal(0, third.CanonicalRowsInserted);
            Assert.Equal(0, third.FactsRecorded);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task ClearFactsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        await db.FinancialPeriods
            .Where(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(period => period.TotalAssets, (decimal?)null)
                .SetProperty(period => period.TotalLiabilities, (decimal?)null)
                .SetProperty(period => period.TotalDebt, (decimal?)null)
                .SetProperty(period => period.CashAndEquivalents, (decimal?)null)
                .SetProperty(period => period.DepreciationAndAmortization, (decimal?)null)
                .SetProperty(period => period.SharesOutstanding, (decimal?)null)
                .SetProperty(period => period.DividendsPerShare, (decimal?)null));
    }

    private async Task<decimal?> AssetsAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        return await db.FinancialPeriods
            .Where(period => EF.Property<Guid>(period, "OpportunityId") == opportunityId)
            .Select(period => period.TotalAssets)
            .FirstOrDefaultAsync();
    }

    private async Task<FinancialPeriod> PeriodAsync(Guid opportunityId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        return await db.FinancialPeriods
            .Where(candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId)
            .FirstAsync();
    }
}
