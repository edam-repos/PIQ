using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.4</c> (<c>WI-0246</c>, <c>DEC-183</c>): the three comparable-company multiples against a hand-computed
/// cohort, the difference between an equity value and an enterprise value and the bridge between them, the analyst's own
/// multiple beside the median rather than instead of it, and an absence wherever the record or the cohort cannot support the
/// arithmetic.
/// </summary>
/// <remarks>
/// The example is checkable by hand: trailing twelve months of net income 400, revenue 800, operating income 480 and
/// depreciation 80 (EBITDA 560) with ten shares, a close of 190, debt 900 and cash 300 — so market value 1 900, net debt 600
/// and enterprise value 2 500. A cohort of P/E 20, P/S 5 and EV/EBITDA 12 then gives 8 000 / 400 / 6720, and the enterprise
/// value crosses to 6 120 of equity. Per share: <b>800</b>, <b>400</b> and <b>612</b>.
/// </remarks>
public sealed class ComparativeMultiplesTests
{
    [Fact]
    public void TheThreeMeasuresProduceThreeDifferentValues()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(), Cohort());

        var pe = Row(model, PeerMeasures.PriceToEarnings);
        Assert.True(pe.IsAssessable, pe.Absence);
        Assert.Equal(400m, pe.Metric);
        Assert.Equal(20m, pe.AppliedMultiple);
        Assert.Equal(8000m, pe.Value);
        Assert.Equal(800m, pe.PerShareValue);

        var ps = Row(model, PeerMeasures.PriceToSales);
        Assert.True(ps.IsAssessable, ps.Absence);
        Assert.Equal(800m, ps.Metric);
        Assert.Equal(5m, ps.AppliedMultiple);
        Assert.Equal(4000m, ps.Value);
        Assert.Equal(400m, ps.PerShareValue);

        var ev = Row(model, PeerMeasures.EnterpriseValueToEbitda);
        Assert.True(ev.IsAssessable, ev.Absence);
        Assert.Equal(560m, ev.Metric);
        Assert.Equal(12m, ev.AppliedMultiple);
        Assert.Equal(6720m, ev.Value);
        Assert.Equal(612m, ev.PerShareValue);

        // The price-to-sales value must not converge on the price-to-earnings value: they divide by different figures.
        Assert.NotEqual(pe.PerShareValue, ps.PerShareValue);
    }

    [Fact]
    public void TheEnterpriseValueCrossesToEquityByItsNamedBridge()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(), Cohort());

        Assert.True(model.Bridge.IsUsable);
        Assert.Equal(900m, model.Bridge.TotalDebt);
        Assert.Equal(300m, model.Bridge.CashAndEquivalents);
        Assert.Equal(600m, model.Bridge.NetDebt);

        var ev = Row(model, PeerMeasures.EnterpriseValueToEbitda);

        // 560 × 12 = 6 720 of enterprise value; less 600 of net debt = 6 120 of equity, over ten shares = 612.
        // The row serves the measure's own value (the enterprise value) and the bridge converts it for the per-share figure.
        Assert.Equal(6720m, ev.Value);
        Assert.Equal(612m, ev.PerShareValue);
        Assert.Equal(ev.Value - model.Bridge.NetDebt, 6120m);

        // The price multiples are equity values already: no bridge is taken from them.
        Assert.Equal(8000m, Row(model, PeerMeasures.PriceToEarnings).Value);
    }

    [Fact]
    public void TheAnalystsMultipleIsServedBesideTheMedianAndNotApplied()
    {
        var pe = Row(PeerMultiplesCalculator.Compute(Inputs(), Cohort()), PeerMeasures.PriceToEarnings);

        Assert.Equal(20m, pe.AppliedMultiple);
        Assert.Equal(22.5m, pe.AnalystMultiple);
        Assert.Equal(12.5m, pe.DeviationPercent);
        Assert.Equal(8000m, pe.Value);
    }

    [Fact]
    public void NoMedianIsAnAbsenceNamingTheMeasureAndTheAnalystsMultiple()
    {
        var model = PeerMultiplesCalculator.Compute(
            Inputs(),
            new PeerMultipleSet("a cohort that carries only a price multiple", [Median(PeerMeasures.PriceToEarnings, 20m)]));

        var ps = Row(model, PeerMeasures.PriceToSales);
        Assert.False(ps.IsAssessable);
        Assert.Null(ps.PerShareValue);
        Assert.Contains("No P/S median", ps.Absence!, StringComparison.Ordinal);

        var ev = Row(model, PeerMeasures.EnterpriseValueToEbitda);
        Assert.False(ev.IsAssessable);
        Assert.Contains("No EV/EBITDA median", ev.Absence!, StringComparison.Ordinal);

        // The analyst's stated multiple is not applied; the answer says so rather than quietly substituting it.
        var stated = PeerMultiplesCalculator.Compute(Inputs(), PeerMultipleSet.Empty("no cohort at all"));
        var pe = Row(stated, PeerMeasures.PriceToEarnings);
        Assert.False(pe.IsAssessable);
        Assert.Contains("22.5", pe.Absence!, StringComparison.Ordinal);
        Assert.Contains("not a peer multiple", pe.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void AMedianBelowThreePeersIsNotApplied()
    {
        var thin = new PeerMultipleSet("two peers", [new PeerMultipleMedian(
            PeerMeasures.PriceToEarnings, false, null, 2, 0, null, null,
            "The cohort holds 2 assessable peer(s) for P/E; 3 are required for a median.")]);

        var pe = Row(PeerMultiplesCalculator.Compute(Inputs(), thin), PeerMeasures.PriceToEarnings);

        Assert.False(pe.IsAssessable);
        Assert.Contains("2 assessable peer(s)", pe.Absence!, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingMetricIsAnAbsenceNamingIt()
    {
        var noNetIncome = PeerMultiplesCalculator.Compute(Inputs(netIncome: 0m), Cohort());
        Assert.Contains("net income", Row(noNetIncome, PeerMeasures.PriceToEarnings).Absence!, StringComparison.OrdinalIgnoreCase);

        var noRevenue = PeerMultiplesCalculator.Compute(Inputs(revenue: 0m), Cohort());
        Assert.Contains("revenue", Row(noRevenue, PeerMeasures.PriceToSales).Absence!, StringComparison.OrdinalIgnoreCase);

        // EBITDA needs both of its components, and the absence names the one that is missing.
        var noDepreciation = PeerMultiplesCalculator.Compute(Inputs(depreciation: null), Cohort());
        Assert.Contains("depreciation and amortisation", Row(noDepreciation, PeerMeasures.EnterpriseValueToEbitda).Absence!, StringComparison.OrdinalIgnoreCase);

        var noOperatingIncome = PeerMultiplesCalculator.Compute(Inputs(operatingIncome: null), Cohort());
        Assert.Contains("operating income", Row(noOperatingIncome, PeerMeasures.EnterpriseValueToEbitda).Absence!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnEnterpriseValueWithoutItsBridgeIsAnAbsenceRatherThanAFirmValue()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(withStocks: false), Cohort());
        var ev = Row(model, PeerMeasures.EnterpriseValueToEbitda);

        Assert.False(ev.IsAssessable);
        Assert.Null(ev.PerShareValue);
        Assert.Contains("total debt", ev.Absence!, StringComparison.Ordinal);
        Assert.Contains("cash", ev.Absence!, StringComparison.Ordinal);
        Assert.Equal(6720m, ev.Value);

        // A price multiple needs no bridge, so it is unaffected.
        Assert.True(Row(model, PeerMeasures.PriceToEarnings).IsAssessable);
    }

    [Fact]
    public void NoShareCountLeavesNoPerShareValue()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(shares: null), Cohort());

        Assert.All(model.Values, row =>
        {
            Assert.False(row.IsAssessable);
            Assert.Null(row.PerShareValue);
            Assert.Contains("share count", row.Absence!, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void EveryRowCarriesTheWindowItWasMeasuredOver()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(), Cohort());

        Assert.All(model.Values, row => Assert.Contains(PeerMultiplesCalculator.Window, row.Label, StringComparison.Ordinal));
        Assert.Contains("trailing-twelve-month", model.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EveryScenarioIsComputedAtTheSameMediansAndItsOwnMultiple()
    {
        var inputs = Inputs() with
        {
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m, 14m),
                Scenario(ValuationScenarioKind.Base, 0.50m, 22.5m),
                Scenario(ValuationScenarioKind.Bull, 0.25m, 30m),
            ],
        };

        var model = PeerMultiplesCalculator.Compute(inputs, Cohort());

        Assert.Equal(9, model.Values.Count);

        // The applied multiple is the cohort's for its own measure in every scenario — one per measure, never pooled —
        // and what differs between scenarios is only the analyst's stated price multiple.
        Assert.All(
            model.Values.Where(row => row.Measure == PeerMeasures.PriceToEarnings),
            row => Assert.Equal(20m, row.AppliedMultiple));
        Assert.All(
            model.Values.Where(row => row.Measure == PeerMeasures.PriceToSales),
            row => Assert.Equal(5m, row.AppliedMultiple));
        Assert.All(
            model.Values.Where(row => row.Measure == PeerMeasures.EnterpriseValueToEbitda),
            row => Assert.Equal(12m, row.AppliedMultiple));

        var peRows = model.Values.Where(row => row.Measure == PeerMeasures.PriceToEarnings).ToArray();
        Assert.Equal([14m, 22.5m, 30m], peRows.Select(row => row.AnalystMultiple!.Value).ToArray());

        // The value is the same in every scenario because the multiple applied is the same; the spectrum's difference for
        // this method would come from the analyst's multiple, which this answer serves beside the median rather than applying.
        Assert.All(peRows, row => Assert.Equal(8000m, row.Value));

        // Only the price multiple carries an analyst's number: it is a price multiple, not three.
        Assert.All(
            model.Values.Where(row => row.Measure != PeerMeasures.PriceToEarnings),
            row => Assert.Null(row.AnalystMultiple));
    }

    [Fact]
    public void TheAnswerStatesTheEquityAndEnterpriseAsymmetry()
    {
        var model = PeerMultiplesCalculator.Compute(Inputs(), Cohort());

        Assert.Contains("enterprise value", model.Note, StringComparison.Ordinal);
        Assert.Contains("never averaged together", model.Note, StringComparison.Ordinal);
        Assert.Contains("not a valuation", model.Note, StringComparison.Ordinal);
        Assert.Contains("the test cohort", model.Basis, StringComparison.Ordinal);
        Assert.Contains("P/E 20", model.Basis, StringComparison.Ordinal);
    }

    private static PeerMultipleValue Row(PeerMultiplesModel model, string measure) =>
        Assert.Single(model.Values, row => row.Measure == measure && row.Kind == ValuationScenarioKind.Base);

    private static PeerMultipleSet Cohort() =>
        new(
            "the test cohort: three tracked peers in one sector",
            [
                Median(PeerMeasures.PriceToEarnings, 20m),
                Median(PeerMeasures.PriceToSales, 5m),
                Median(PeerMeasures.EnterpriseValueToEbitda, 12m),
            ]);

    private static PeerMultipleMedian Median(string measure, decimal value) =>
        new(measure, true, value, 3, 0, value, value, "Median over 3 assessable peer(s); 0 excluded for a missing fact.");

    private static ValuationMethodInputs Inputs(
        decimal netIncome = 400m,
        decimal revenue = 800m,
        decimal? operatingIncome = 480m,
        decimal? depreciation = 80m,
        decimal? shares = 10m,
        bool withStocks = true) =>
        new(
            Aggregates(netIncome, revenue, operatingIncome, depreciation, shares, withStocks),
            [Scenario(ValuationScenarioKind.Base, 1m, 22.5m)],
            3,
            0.025m,
            0.20m,
            0m,
            0m,
            0.4m,
            0.4m,
            0.2m,
            1,
            "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9");

    private static ValuationScenarioParameters Scenario(
        ValuationScenarioKind kind,
        decimal probability,
        decimal peerMultiple) =>
        new(kind, probability, 0.08m, 0.10m, peerMultiple, 0.03m);

    private static ValuationAggregates Aggregates(
        decimal netIncome,
        decimal revenue,
        decimal? operatingIncome,
        decimal? depreciation,
        decimal? shares,
        bool withStocks) =>
        new(
            revenue,
            netIncome,
            40m,
            200m,
            operatingIncome,
            depreciation,
            0.5m,
            ValuationAggregateCalculator.StatementDividendsSource,
            shares,
            shares is null ? null : ValuationAggregateCalculator.DerivedSharesSource,
            190m,
            new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
            4,
            4,
            ValuationAggregateCalculator.FourQuarterBasis,
            null,
            withStocks
                ? new ValuationStockFacts(5_000m, 3_000m, 900m, 300m, shares, new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc))
                : null);
}


