using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0242</c>: market capitalisation, enterprise value, EBITDA and the per-share conversion are derived from
/// recorded facts and nothing else — a missing component leaves the figure <b>absent with the component named</b>, never a
/// smaller or larger number that would look complete; balance-sheet facts are stocks taken from the latest period while
/// the flows are summed over the identified run; and a filed share count beats the net-income ÷ EPS derivation, with the
/// source travelling in the answer.
/// </summary>
public sealed class ValuationDerivationsTests
{
    private static readonly DateTime LastSession = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheEnterpriseValueAddsRecordedDebtAndSubtractsRecordedCash()
    {
        var aggregates = Aggregates();
        var derivations = ValuationDerivationCalculator.Compute(aggregates);

        // 190 close × 7.5 shares = 1 425; + 900 debt − 300 cash = 2 025.
        Assert.Equal(1_425m, derivations.MarketCapitalization.Value);
        Assert.Equal(2_025m, derivations.EnterpriseValue.Value);
        Assert.Null(derivations.EnterpriseValue.Absence);
        Assert.Contains("market capitalisation + recorded total debt − recorded cash", derivations.EnterpriseValue.Basis);
    }

    [Fact]
    public void AMissingCashFigureLeavesEnterpriseValueAbsentRatherThanLarger()
    {
        var derivations = ValuationDerivationCalculator.Compute(Aggregates(cash: null));

        Assert.Equal(1_425m, derivations.MarketCapitalization.Value);
        Assert.Null(derivations.EnterpriseValue.Value);
        Assert.Contains("Cash and equivalents are not recorded", derivations.EnterpriseValue.Absence);
        Assert.Contains("larger figure", derivations.EnterpriseValue.Absence);
    }

    [Fact]
    public void AMissingDebtFigureLeavesEnterpriseValueAbsentRatherThanSmaller()
    {
        var derivations = ValuationDerivationCalculator.Compute(Aggregates(debt: null));

        Assert.Null(derivations.EnterpriseValue.Value);
        Assert.Contains("Total debt is not recorded", derivations.EnterpriseValue.Absence);
        Assert.Contains("smaller figure", derivations.EnterpriseValue.Absence);
    }

    [Fact]
    public void EbitdaAddsDepreciationToTheTrailingTwelveMonthsOperatingIncome()
    {
        var derivations = ValuationDerivationCalculator.Compute(Aggregates());

        // Four quarters of 120 operating income is 480; four quarters of 20 depreciation is 80; EBITDA is 560.
        Assert.Equal(560m, derivations.Ebitda.Value);
        Assert.Contains("operating income + depreciation", derivations.Ebitda.Basis);
    }

    [Fact]
    public void AMissingDepreciationFigureLeavesEbitdaAbsent()
    {
        var derivations = ValuationDerivationCalculator.Compute(Aggregates(depreciation: null));

        Assert.Null(derivations.Ebitda.Value);
        Assert.Contains("Depreciation and amortisation are not recorded", derivations.Ebitda.Absence);
    }

    [Fact]
    public void TheStatementShareCountBeatsTheNetIncomeDerivationAndSaysSo()
    {
        var aggregates = Aggregates();

        Assert.Equal(7.5m, aggregates.SharesOutstanding);
        Assert.Equal(ValuationAggregateCalculator.StatementSharesSource, aggregates.SharesSource);
        Assert.Equal(1_425m, ValuationDerivationCalculator.Compute(aggregates).MarketCapitalization.Value);
    }

    [Fact]
    public void WithoutAStatementShareCountTheDerivationIsUsed()
    {
        var aggregates = Aggregates(shares: null);

        // 400 of net income over 40 of EPS is ten shares, and the source says it is a derivation.
        Assert.Equal(10m, aggregates.SharesOutstanding);
        Assert.Equal(ValuationAggregateCalculator.DerivedSharesSource, aggregates.SharesSource);
    }

    [Fact]
    public void APerShareFigureIsAbsentWithoutAShareCountAndNamesWhy()
    {
        var aggregates = Aggregates(shares: null, netIncome: 0m);

        Assert.Null(aggregates.SharesOutstanding);

        var perShare = ValuationDerivationCalculator.PerShare("Net income", 400m, aggregates);

        Assert.Null(perShare.Value);
        Assert.Contains("No share count is recorded", perShare.Absence);
    }

    [Fact]
    public void APerShareFigureNamesTheSourceItDividedBy()
    {
        var perShare = ValuationDerivationCalculator.PerShare("Net income", 100m, Aggregates());

        Assert.Equal(13.3333m, perShare.Value);
        Assert.Contains(ValuationAggregateCalculator.StatementSharesSource, perShare.Basis);
        Assert.Null(perShare.Absence);
    }

    [Fact]
    public void BalanceSheetFactsAreStocksAndFlowsAreSummed()
    {
        var aggregates = Aggregates();

        // The balance sheet is the latest period's position, not four quarters added together.
        Assert.Equal(5_000m, aggregates.Stocks!.TotalAssets);
        Assert.Equal(3_000m, aggregates.Stocks.TotalLiabilities);
        Assert.Equal(900m, aggregates.Stocks.TotalDebt);

        // Depreciation and dividends are flows: they are summed over the identified run.
        Assert.Equal(80m, aggregates.DepreciationAndAmortization);
        Assert.Equal(2m, aggregates.DividendsPerShare);
        Assert.Equal(ValuationAggregateCalculator.StatementDividendsSource, aggregates.DividendsSource);
    }

    [Fact]
    public void TheAssetFloorBecomesAssessableWhenTheLatestPeriodCarriesBothSides()
    {
        var coverage = ValuationCoverageCalculator.Assess(Aggregates());

        var assetBased = coverage.Single(row => row.Method == ValuationMethods.AssetBased);
        Assert.True(assetBased.IsAssessable);
        Assert.Contains("net tangible floor", assetBased.Reason);

        var missing = ValuationCoverageCalculator
            .Assess(Aggregates(liabilities: null))
            .Single(row => row.Method == ValuationMethods.AssetBased);

        Assert.False(missing.IsAssessable);
        Assert.Contains("total liabilities", missing.Reason);
    }

    private static ValuationAggregates Aggregates(
        decimal? cash = 300m,
        decimal? debt = 900m,
        decimal? depreciation = 20m,
        decimal? shares = 7.5m,
        decimal? liabilities = 3_000m,
        decimal netIncome = 100m)
    {
        var periods = new[]
        {
            Quarter(2025, 3, 31, 2_500m, netIncome, 10m, 50m, 120m, depreciation, shares, liabilities, debt, cash),
            Quarter(2025, 6, 30, 2_700m, netIncome, 10m, 50m, 120m, depreciation, shares, liabilities, debt, cash),
            Quarter(2025, 9, 30, 2_900m, netIncome, 10m, 50m, 120m, depreciation, shares, liabilities, debt, cash),
            Quarter(2025, 12, 31, 5_000m, netIncome, 10m, 50m, 120m, depreciation, shares, liabilities, debt, cash),
        };

        return ValuationAggregateCalculator.Compute(periods, [new ValuationBar(LastSession, 190m, 0m)]);
    }

    /// <summary>
    /// One quarter. <paramref name="assets"/> is a stock, so the last quarter's value is what the aggregates must report —
    /// which is why each quarter carries a different one.
    /// </summary>
    private static ValuationStatementPeriod Quarter(
        int year,
        int month,
        int day,
        decimal assets,
        decimal netIncome,
        decimal eps,
        decimal freeCashFlow,
        decimal operatingIncome,
        decimal? depreciation,
        decimal? shares,
        decimal? liabilities,
        decimal? debt,
        decimal? cash) =>
        new(
            new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc),
            $"Q{((month - 1) / 3) + 1}",
            Revenue: 200m,
            NetIncome: netIncome,
            Eps: eps,
            FreeCashFlow: freeCashFlow,
            OperatingIncome: operatingIncome,
            DepreciationAndAmortization: depreciation,
            TotalAssets: assets,
            TotalLiabilities: liabilities,
            TotalDebt: debt,
            CashAndEquivalents: cash,
            SharesOutstanding: shares,
            DividendsPerShare: 0.5m);
}
