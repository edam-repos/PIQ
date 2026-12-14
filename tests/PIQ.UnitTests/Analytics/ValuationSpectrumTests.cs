using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.5</c> (<c>WI-0248</c>, <c>DEC-184</c>): the composite as a weighted mean over the methods that produced a value,
/// the count and the weighted share that travel with it, the probability-weighted value, the dispersion about it, the range, the
/// base-case disagreement, and the two refusals that stop a malformed contract before any arithmetic.
/// </summary>
/// <remarks>
/// Every number here is checkable by hand. The example's own figures are the ones <c>WAVE-4.4</c> already pinned: a peer cohort
/// of P/E 20 over trailing twelve months of net income 400 and ten shares gives <b>800</b> per share, a trailing dividend of 2.00
/// grown at 2% and discounted at 10% gives <b>25.50</b>, and the balance sheet (5 000 assets, 3 000 liabilities, ten shares)
/// gives a liquidation floor of <b>200</b>. The discounted cash flow is asserted against the calculator that produced it, because
/// its value is a projection this suite should not restate.
/// </remarks>
public sealed class ValuationSpectrumTests
{
    [Fact]
    public void TheCompositeIsAMeanOverTheMethodsThatProducedAValue()
    {
        // Four methods, weights summing to one: 0.4 × 100 + 0.3 × 200 + 0.2 × 50 + 0.1 × 150 = 125.
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.4m, 100m),
                Reading("B", 0.3m, 200m),
                Reading("C", 0.2m, 50m),
                Reading("D", 0.1m, 150m),
            ]);

        Assert.Equal(125m, scenario.Composite);
        Assert.Equal(4, scenario.MethodCount);
        Assert.Equal(1m, scenario.WeightedShare);
        Assert.Null(scenario.Absence);
    }

    [Fact]
    public void ATwoMethodCompositeCarriesItsCountAndItsWeightedShare()
    {
        // One weighted method is absent, so its 0.2 leaves the numerator and the denominator alike: (0.4 × 100 + 0.4 × 200) ÷ 0.8.
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.4m, 100m),
                Reading("B", 0.4m, 200m),
                Reading("C", 0.2m, null, "no value in this scenario"),
            ]);

        Assert.Equal(150m, scenario.Composite);
        Assert.Equal(2, scenario.MethodCount);
        Assert.Equal(0.8m, scenario.WeightedShare);
    }

    [Fact]
    public void AOneMethodCompositeIsThatMethodAndSaysHowLittleOfTheWeightsItUsed()
    {
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.4m, 300m),
                Reading("B", 0.4m, null, "no value in this scenario"),
                Reading("C", 0.2m, null, "no value in this scenario"),
            ]);

        // A mean over one method is that method — not scaled up to fill the missing weight, and not reported as the whole view.
        Assert.Equal(300m, scenario.Composite);
        Assert.Equal(1, scenario.MethodCount);
        Assert.Equal(0.4m, scenario.WeightedShare);
    }

    [Fact]
    public void AZeroWeightMethodIsMeasuredAndNotWeighted()
    {
        // The liquidation floor's shape: it carries a value and no weight, so it is served and does not compose.
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.7m, 100m),
                Reading("Liquidation floor", 0m, 999m),
                Reading("C", 0.3m, 300m),
            ]);

        Assert.Equal(160m, scenario.Composite);
        Assert.Equal(2, scenario.MethodCount);
        Assert.Equal(1m, scenario.WeightedShare);

        var floor = Assert.Single(scenario.Methods, method => method.Method == "Liquidation floor");
        Assert.True(floor.IsAssessable);
        Assert.False(floor.CountsInComposite);
    }

    [Fact]
    public void ANegativeMethodValueIsAValueAndNotAnAbsence()
    {
        // A multiple over a loss-making period, or a floor below net debt, can legitimately be negative. Dropping it would be the
        // platform choosing; the composite is a mean over the methods that produced a value, whatever its sign (DEC-184 point 11).
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.5m, 100m),
                Reading("B", 0.5m, -20m),
            ]);

        Assert.Equal(40m, scenario.Composite);
        Assert.Equal(2, scenario.MethodCount);
    }

    [Fact]
    public void AScenarioWithNoMethodIsAbsentAndSaysWhy()
    {
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Bull,
            0.25m,
            [
                Reading("A", 0.4m, null, "the record holds no revenue"),
                Reading("B", 0.4m, null, "no share count is recorded"),
                Reading("C", 0.2m, null, "no dividend was recorded"),
                Reading("Liquidation floor", 0m, null, "the record lacks total assets"),
            ]);

        Assert.Null(scenario.Composite);
        Assert.Equal(0, scenario.MethodCount);
        Assert.Equal(0m, scenario.WeightedShare);
        Assert.NotNull(scenario.Absence);
        Assert.Contains("absent", scenario.Absence, StringComparison.Ordinal);

        // A mean over nothing is not zero (DEC-042), and the reason names the methods that would have carried the weights.
        Assert.Contains("the record holds no revenue", scenario.Absence, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWeightedValueIsTheProbabilityWeightedComposite()
    {
        var aggregates = ValuationSpectrumCalculator.Aggregate(
            [
                Composed(ValuationScenarioKind.Bear, 0.25m, 80m),
                Composed(ValuationScenarioKind.Base, 0.50m, 100m),
                Composed(ValuationScenarioKind.Bull, 0.25m, 120m),
            ]);

        // 0.25 × 80 + 0.50 × 100 + 0.25 × 120 = 20 + 50 + 30 = 100.
        Assert.Equal(100m, aggregates.WeightedValue);
        Assert.Equal(3, aggregates.ScenarioCount);
        Assert.Equal(1m, aggregates.ProbabilityMass);

        // The range is the composites themselves.
        Assert.Equal(80m, aggregates.RangeLow);
        Assert.Equal(120m, aggregates.RangeHigh);
    }

    [Fact]
    public void DispersionIsTheWeightedStandardDeviationAboutTheWeightedValue()
    {
        // Probabilities 0.6 and 0.4: 0.6 × 100 + 0.4 × 200 = 140, and √(0.6 × 40² + 0.4 × 60²) = √2 400 = 48.9898.
        // An unweighted standard deviation would be 50, so this number proves the weights are in the arithmetic.
        var aggregates = ValuationSpectrumCalculator.Aggregate(
            [
                Composed(ValuationScenarioKind.Bear, 0.6m, 100m),
                Composed(ValuationScenarioKind.Bull, 0.4m, 200m),
            ]);

        Assert.Equal(140m, aggregates.WeightedValue);
        Assert.Equal(48.9898m, aggregates.Dispersion);
        Assert.Equal(2, aggregates.ScenarioCount);
    }

    [Fact]
    public void OneScenarioHasNoSpreadAboutItself()
    {
        var aggregates = ValuationSpectrumCalculator.Aggregate([Composed(ValuationScenarioKind.Base, 1m, 250m)]);

        Assert.Equal(250m, aggregates.WeightedValue);
        Assert.Equal(0m, aggregates.Dispersion);
        Assert.Equal(250m, aggregates.RangeLow);
        Assert.Equal(250m, aggregates.RangeHigh);
        Assert.Null(aggregates.Disagreement);
        Assert.Equal(0, aggregates.DisagreementMethodCount);
    }

    [Fact]
    public void TheBaseCaseDisagreementIsTheSpreadBetweenItsMethods()
    {
        // The base case composes 0.2 × 90 + 0.6 × 100 + 0.2 × 110 = 100, and its methods span 110 − 90 = 20 — a fifth of it.
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 0.2m, 90m),
                Reading("B", 0.6m, 100m),
                Reading("C", 0.2m, 110m),
            ]);

        var aggregates = ValuationSpectrumCalculator.Aggregate([scenario]);

        Assert.Equal(100m, aggregates.BaseComposite);
        Assert.Equal(20m, aggregates.Disagreement);
        Assert.Equal(20m, aggregates.DisagreementPercent);
        Assert.Equal(3, aggregates.DisagreementMethodCount);
    }

    [Fact]
    public void ASingleMethodBaseCaseDisagreesWithNobody()
    {
        var scenario = ValuationSpectrumCalculator.Compose(
            ValuationScenarioKind.Base,
            0.5m,
            [
                Reading("A", 1m, 300m),
                Reading("Liquidation floor", 0m, 200m),
            ]);

        var aggregates = ValuationSpectrumCalculator.Aggregate([scenario]);

        // The floor is measured and does not count: the spread is between the methods that composed, and there is one.
        Assert.Equal(300m, aggregates.BaseComposite);
        Assert.Equal(0m, aggregates.Disagreement);
        Assert.Equal(0m, aggregates.DisagreementPercent);
        Assert.Equal(1, aggregates.DisagreementMethodCount);
    }

    [Fact]
    public void AWeightSetThatDoesNotSumToOneIsRefusedBeforeAnyArithmetic()
    {
        var inputs = Inputs() with { PeerMultipleWeight = 0.5m, DiscountedCashFlowWeight = 0.5m, DividendDiscountWeight = 0.5m };

        var refusal = ValuationSpectrumCalculator.Refusal(inputs);
        Assert.NotNull(refusal);
        Assert.Contains("1.5", refusal, StringComparison.Ordinal);
        Assert.Contains("weights", refusal, StringComparison.Ordinal);

        var spectrum = ValuationSpectrumCalculator.Compute(inputs, Cohort());

        Assert.False(spectrum.IsAssessable);
        Assert.Null(spectrum.WeightedValue);
        Assert.Empty(spectrum.Scenarios);
        Assert.Null(spectrum.Floor);
        Assert.NotNull(spectrum.Refusal);
        Assert.Contains("No arithmetic was performed", spectrum.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void AProbabilitySetThatDoesNotSumToOneIsRefusedBeforeAnyArithmetic()
    {
        var inputs = Inputs() with
        {
            Scenarios =
            [
                Scenario(Bear, 0.25m, 20m),
                Scenario(Base, 0.50m, 20m),
                Scenario(Bull, 0.50m, 20m),
            ],
        };

        var refusal = ValuationSpectrumCalculator.Refusal(inputs);
        Assert.NotNull(refusal);
        Assert.Contains("1.25", refusal, StringComparison.Ordinal);
        Assert.Contains("probabilities", refusal, StringComparison.Ordinal);

        Assert.False(ValuationSpectrumCalculator.Compute(inputs, Cohort()).IsAssessable);
    }

    [Fact]
    public void AWeightSetThatSumsToOneIsNotRefused()
    {
        Assert.Null(ValuationSpectrumCalculator.Refusal(Inputs()));
    }

    [Fact]
    public void TheSpectrumWeightsTheValuesTheFourCalculatorsProduced()
    {
        var inputs = Inputs();
        var spectrum = ValuationSpectrumCalculator.Compute(inputs, Cohort());

        Assert.Null(spectrum.Refusal);
        Assert.True(spectrum.IsAssessable);

        var baseScenario = Assert.Single(spectrum.Scenarios, scenario => scenario.Kind == Base);
        Assert.Equal(3, baseScenario.MethodCount);
        Assert.Equal(1m, baseScenario.WeightedShare);

        var peers = ReadingOf(baseScenario, ValuationMethods.PeerMultiples);
        var cashFlow = ReadingOf(baseScenario, ValuationMethods.DiscountedCashFlow);
        var dividend = ReadingOf(baseScenario, ValuationMethods.DividendDiscount);

        // 400 of trailing net income × the P/E median of 20 = 8 000 of equity, over ten shares.
        Assert.Equal(800m, peers.PerShareValue);

        // 2.00 grown at 2% = 2.04, over the 10% discount rate less the 2% growth = 0.08 → 25.50.
        Assert.Equal(25.5m, dividend.PerShareValue);

        // The cash flow value is the projector's, asserted against the projector rather than restated here.
        var dcf = DiscountedCashFlowCalculator.Compute(inputs)
            .Scenarios.Single(scenario => scenario.Kind == Base)
            .PerShareValue;

        Assert.Equal(dcf, cashFlow.PerShareValue);

        // 0.4 × 800 + 0.4 × the cash flow + 0.2 × 25.50, over the full 1.0 of weights.
        var expected = Math.Round(
            (0.4m * 800m + 0.4m * dcf!.Value + 0.2m * 25.5m) / 1m,
            4,
            MidpointRounding.AwayFromZero);

        Assert.Equal(expected, baseScenario.Composite);
    }

    [Fact]
    public void TheMultiplesEnterTheCompositeOnceAtTheirPriceMeasure()
    {
        var baseScenario = Assert.Single(
            ValuationSpectrumCalculator.Compute(Inputs(), Cohort()).Scenarios,
            scenario => scenario.Kind == Base);

        // One reading, not three: P/E, P/S and EV/EBITDA are never averaged with each other (DEC-184 point 2).
        var peers = Assert.Single(baseScenario.Methods, method => method.Method == ValuationMethods.PeerMultiples);

        Assert.StartsWith(PeerMeasures.PriceToEarnings, peers.Label, StringComparison.Ordinal);
        Assert.Contains(PeerMultiplesCalculator.Window, peers.Label, StringComparison.Ordinal);
        Assert.Equal(0.4m, peers.Weight);
    }

    [Fact]
    public void TheFloorIsMeasuredBesideTheSpectrumAndCarriesNoWeight()
    {
        var spectrum = ValuationSpectrumCalculator.Compute(Inputs(), Cohort());

        // (5 000 assets − 3 000 liabilities − 0 preferred − 0 intangibles) over ten shares.
        Assert.NotNull(spectrum.Floor);
        Assert.True(spectrum.Floor!.IsAssessable);
        Assert.Equal(200m, spectrum.Floor.PerShareValue);
        Assert.Contains("Liquidation floor", spectrum.Floor.Label, StringComparison.Ordinal);

        var baseScenario = Assert.Single(spectrum.Scenarios, scenario => scenario.Kind == Base);
        var floor = ReadingOf(baseScenario, ValuationMethods.AssetBased);

        Assert.Equal(200m, floor.PerShareValue);
        Assert.Equal(0m, floor.Weight);
        Assert.False(floor.CountsInComposite);

        // It is in the table and outside the arithmetic: no composite equals it by construction.
        Assert.NotEqual(200m, baseScenario.Composite);
        Assert.Contains("carries no weight", spectrum.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoRunsOverTheSameInputsProduceOneFingerprint()
    {
        var first = ValuationSpectrumCalculator.Compute(Inputs(), Cohort());
        var second = ValuationSpectrumCalculator.Compute(Inputs(), Cohort());

        Assert.Equal(64, first.EvidenceFingerprint.Length);
        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
    }

    [Fact]
    public void AChangedCohortChangesTheFingerprint()
    {
        var first = ValuationSpectrumCalculator.Compute(Inputs(), Cohort());
        var second = ValuationSpectrumCalculator.Compute(Inputs(), Cohort(peMedian: 21m));

        Assert.NotEqual(first.EvidenceFingerprint, second.EvidenceFingerprint);
    }

    [Fact]
    public void AScenarioThatProducedNoCompositeIsLeftOutOfTheWeightedValueAndTheMassSaysSo()
    {
        // The weighted value is a mean over the scenarios that have one: (0.25 × 80 + 0.50 × 100) ÷ 0.75, not the 55 a
        // sum-over-a-missing-scenario would give.
        var aggregates = ValuationSpectrumCalculator.Aggregate(
            [
                Composed(ValuationScenarioKind.Bear, 0.25m, 80m),
                Composed(ValuationScenarioKind.Base, 0.50m, 100m),
                Composed(ValuationScenarioKind.Bull, 0.25m, null),
            ]);

        Assert.Equal(93.3333m, aggregates.WeightedValue);
        Assert.Equal(2, aggregates.ScenarioCount);
        Assert.Equal(0.75m, aggregates.ProbabilityMass);
        Assert.NotNull(aggregates.Dispersion);
    }

    [Fact]
    public void TheAnswerStatesWhatTheSpectrumIsAndIsNot()
    {
        var spectrum = ValuationSpectrumCalculator.Compute(Inputs(), Cohort());

        Assert.Contains("moves no score", spectrum.Note, StringComparison.Ordinal);
        Assert.Contains("recommends nothing", spectrum.Note, StringComparison.Ordinal);
        Assert.Contains("version 1", spectrum.Basis, StringComparison.Ordinal);
        Assert.Contains("peer multiples 0.4", spectrum.Basis, StringComparison.Ordinal);
        Assert.Contains("the test cohort", spectrum.Basis, StringComparison.Ordinal);
    }

    private static readonly ValuationScenarioKind Bear = ValuationScenarioKind.Bear;
    private static readonly ValuationScenarioKind Base = ValuationScenarioKind.Base;
    private static readonly ValuationScenarioKind Bull = ValuationScenarioKind.Bull;

    private static ValuationMethodReading Reading(string method, decimal weight, decimal? value, string? absence = null) =>
        new(method, method, weight, value, value is null ? absence ?? "no value" : absence);

    private static ValuationMethodReading ReadingOf(ValuationSpectrumScenario scenario, string method) =>
        Assert.Single(scenario.Methods, reading => reading.Method == method);

    private static ValuationSpectrumScenario Composed(
        ValuationScenarioKind kind,
        decimal probability,
        decimal? composite) =>
        new(kind, probability, [], composite, composite is null ? 0 : 1, composite is null ? 0m : 1m, null);

    private static PeerMultipleSet Cohort(decimal peMedian = 20m) =>
        new(
            "the test cohort: three tracked peers in one sector",
            [
                Median(PeerMeasures.PriceToEarnings, peMedian),
                Median(PeerMeasures.PriceToSales, 5m),
                Median(PeerMeasures.EnterpriseValueToEbitda, 12m),
            ]);

    private static PeerMultipleMedian Median(string measure, decimal value) =>
        new(measure, true, value, 3, 0, value, value, $"Median over 3 assessable peer(s) for {measure}; 0 excluded.");

    private static ValuationScenarioParameters Scenario(
        ValuationScenarioKind kind,
        decimal probability,
        decimal peerMultiple) =>
        new(kind, probability, GrowthRate: 0.08m, DiscountRate: 0.10m, peerMultiple, DividendGrowthRate: 0.02m);

    private static ValuationMethodInputs Inputs() =>
        new(
            new ValuationAggregates(
                800m,
                400m,
                40m,
                200m,
                480m,
                80m,
                2m,
                ValuationAggregateCalculator.StatementDividendsSource,
                10m,
                ValuationAggregateCalculator.DerivedSharesSource,
                190m,
                new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
                4,
                4,
                ValuationAggregateCalculator.FourQuarterBasis,
                null,
                new ValuationStockFacts(
                    5_000m,
                    3_000m,
                    900m,
                    300m,
                    10m,
                    new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc))),
            [
                Scenario(Bear, 0.25m, 20m),
                Scenario(Base, 0.50m, 20m),
                Scenario(Bull, 0.25m, 20m),
            ],
            HorizonYears: 3,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            AssumptionSetVersion: 1,
            AssumptionSetFingerprint: "0a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f9");
}

