using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-4.4</c> (<c>WI-0246</c>, <c>DEC-183</c>) against the real system of record: the tracked cohort's three
/// medians — including the EV/EBITDA <c>DEC-183</c> adds — are derived from recorded statements, and the multiples apply them
/// to a subject's own record, crossing the enterprise value to equity by the recorded net debt.
/// </summary>
/// <remarks>
/// The subject's four quarters carry revenue 300, net income 125 and earnings per share 12.5 (so a trailing year of 1 200,
/// 500 and 50, with ten derived shares); the three peers carry 200, 100 and 10 each (800, 400, 40 and ten shares). Every row
/// records operating income, depreciation, debt 900 and cash 300, and the seeded close is 190. Medians: P/E 4.75, P/S 2.375,
/// EV/EBITDA 4.4643 — so the subject's P/E value is 2 375 (237.5 per share), its P/S value 2 850 (285) and its EV/EBITDA
/// enterprise value 3 125.01, crossing to 2 525.01 of equity (252.501 per share).
/// </remarks>
[Trait("Category", "Integration")]
public sealed class ComparativeMultiplesInputTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public ComparativeMultiplesInputTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheThreeMeasuresComputeOnTheRecordedCohort()
    {
        var sector = "Sector-" + Guid.NewGuid().ToString("N")[..8];
        var subjectSymbol = CanonicalSeed.NewSymbol();
        var peers = new[] { CanonicalSeed.NewSymbol(), CanonicalSeed.NewSymbol(), CanonicalSeed.NewSymbol() };

        try
        {
            var subjectId = await SeedAsync(subjectSymbol, sector, revenue: 300m, netIncome: 125m, eps: 12.5m, operatingIncome: 150m, depreciation: 25m);

            foreach (var peer in peers)
            {
                await SeedAsync(peer, sector, revenue: 200m, netIncome: 100m, eps: 10m, operatingIncome: 120m, depreciation: 20m);
            }

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            var authored = await assumptions.AuthorAsync(subjectId, Draft(), "integration-test");
            Assert.Equal(201, authored.StatusCode);

            var coverage = scope.ServiceProvider.GetRequiredService<IValuationInputService>();
            var cohort = await coverage.GetCohortAsync(subjectId);

            Assert.NotNull(cohort);

            // The cohort is the tracked sector: three peers, each measured, and the subject is never its own peer.
            Assert.Equal(3, cohort!.Rows.Count);
            Assert.DoesNotContain(cohort.Rows, row => row.Symbol == subjectSymbol);
            Assert.True(cohort.Pe.IsAssessable);
            Assert.Equal(4.75m, cohort.Pe.Median);
            Assert.Equal(2.375m, cohort.Ps.Median);

            // The EV/EBITDA median is the one DEC-183 adds: (1 900 market value + 600 net debt) over 560 of EBITDA.
            Assert.True(cohort.Ebitda.IsAssessable, cohort.Ebitda.Reason);
            Assert.Equal(4.4643m, cohort.Ebitda.Median);
            Assert.Equal(3, cohort.Ebitda.Count);

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(subjectId);
            Assert.NotNull(read);
            Assert.Null(read!.Absence);

            var model = PeerMultiplesCalculator.Compute(read.Inputs!, PeerMultipleSetBuilder.From(cohort));

            var pe = Row(model, PeerMeasures.PriceToEarnings);
            Assert.True(pe.IsAssessable, pe.Absence);
            Assert.Equal(4.75m, pe.AppliedMultiple);
            Assert.Equal(2375m, pe.Value);
            Assert.Equal(237.5m, pe.PerShareValue);

            var ps = Row(model, PeerMeasures.PriceToSales);
            Assert.True(ps.IsAssessable, ps.Absence);
            Assert.Equal(2.375m, ps.AppliedMultiple);
            Assert.Equal(2850m, ps.Value);
            Assert.Equal(285m, ps.PerShareValue);

            var ev = Row(model, PeerMeasures.EnterpriseValueToEbitda);
            Assert.True(ev.IsAssessable, ev.Absence);
            Assert.Equal(4.4643m, ev.AppliedMultiple);
            Assert.Equal(700m, ev.Metric);
            Assert.Equal(3125.01m, ev.Value);
            Assert.Equal(252.501m, ev.PerShareValue);

            // The bridge is the recorded balance sheet, and it is what turns the enterprise value into a share price.
            Assert.Equal(900m, model.Bridge.TotalDebt);
            Assert.Equal(300m, model.Bridge.CashAndEquivalents);
            Assert.Equal(600m, model.Bridge.NetDebt);
            Assert.Equal(ev.Value - model.Bridge.NetDebt, 2525.01m);

            // The three measures are three different numbers, and each says the window it was measured over.
            Assert.NotEqual(pe.PerShareValue, ps.PerShareValue);
            Assert.All(model.Values, row => Assert.Contains(PeerMultiplesCalculator.Window, row.Label, StringComparison.Ordinal));
            Assert.Contains("The cohort: Tracked opportunities whose recorded sector", model.Basis, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, subjectSymbol);

            foreach (var peer in peers)
            {
                await CanonicalSeed.DeleteAsync(_factory, peer);
            }
        }
    }

    [Fact]
    public async Task WithoutACohortTheMultipleIsAnAbsenceAndNotAFigure()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await SeedAsync(symbol, "Sector-" + Guid.NewGuid().ToString("N")[..8], 300m, 125m, 12.5m, 150m, 25m);

            using var scope = _factory.Services.CreateScope();
            var assumptions = scope.ServiceProvider.GetRequiredService<IValuationAssumptionService>();
            await assumptions.AuthorAsync(opportunityId, Draft(), "integration-test");

            var coverage = scope.ServiceProvider.GetRequiredService<IValuationInputService>();
            var cohort = await coverage.GetCohortAsync(opportunityId);

            Assert.NotNull(cohort);
            Assert.False(cohort!.Pe.IsAssessable);

            var assembler = scope.ServiceProvider.GetRequiredService<IValuationMethodInputService>();
            var read = await assembler.GetAsync(opportunityId);

            var model = PeerMultiplesCalculator.Compute(read!.Inputs!, PeerMultipleSetBuilder.From(cohort));
            var pe = Row(model, PeerMeasures.PriceToEarnings);

            Assert.False(pe.IsAssessable);
            Assert.Null(pe.PerShareValue);
            Assert.Contains("No P/E median", pe.Absence!, StringComparison.Ordinal);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<Guid> SeedAsync(
        string symbol,
        string sector,
        decimal revenue,
        decimal netIncome,
        decimal eps,
        decimal operatingIncome,
        decimal depreciation)
    {
        var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

        await CanonicalSeed.IngestTickerProfileAsync(_factory, opportunityId, symbol, sector);

        // The seed's third argument is a gross-margin percentage, not net income: net income is set on the period itself, and
        // the derived share count then comes from net income ÷ EPS (WAVE-4.1).
        var quarters = new[]
        {
            CanonicalSeed.Period(new DateTime(2025, 3, 31, 0, 0, 0, DateTimeKind.Utc), revenue, 50m, eps, 50m),
            CanonicalSeed.Period(new DateTime(2025, 6, 30, 0, 0, 0, DateTimeKind.Utc), revenue, 50m, eps, 50m),
            CanonicalSeed.Period(new DateTime(2025, 9, 30, 0, 0, 0, DateTimeKind.Utc), revenue, 50m, eps, 50m),
            CanonicalSeed.Period(new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc), revenue, 50m, eps, 50m),
        };

        foreach (var period in quarters)
        {
            period.NetIncome = netIncome;
            period.OperatingIncome = operatingIncome;
            period.DepreciationAndAmortization = depreciation;
            period.TotalAssets = 5_000m;
            period.TotalLiabilities = 3_000m;
            period.TotalDebt = 900m;
            period.CashAndEquivalents = 300m;
            period.DividendsPerShare = 0.5m;
        }

        await CanonicalSeed.AddFinancialsAsync(_factory, opportunityId, quarters);

        return opportunityId;
    }

    private static PeerMultipleValue Row(PeerMultiplesModel model, string measure) =>
        Assert.Single(model.Values, row => row.Measure == measure && row.Kind == ValuationScenarioKind.Base);

    private static ValuationAssumptionDraft Draft() =>
        new(
            HorizonYears: 3,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                new("Bear", 0.25m, 0.02m, 0.09m, 14m, 0.03m),
                new("Base", 0.50m, 0.08m, 0.10m, 22.5m, 0.03m),
                new("Bull", 0.25m, 0.15m, 0.11m, 30m, 0.03m),
            ],
            Peers: [],
            Reason: "The comparative-multiples proof.");
}

