using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.3</c> (<c>WI-0243</c>, <c>DEC-179</c>): an authored assumption set is complete or refused — every blank
/// parameter is named rather than defaulted, the probabilities and the method weights must each sum to one inside one
/// tolerance, a discount rate must be strictly above the terminal growth rate, and the content fingerprint identifies the
/// numbers rather than the version or the reason.
/// </summary>
public sealed class ValuationAssumptionRulesTests
{
    private static readonly DateTime PeerDate = new(2026, 11, 30);

    [Fact]
    public void ACompleteSetIsAcceptedAndItsScenariosComeInBearBaseBullOrder()
    {
        var validation = ValuationAssumptionRules.Validate(Complete());

        Assert.True(validation.IsAccepted);
        Assert.Empty(validation.Refusals);
        Assert.Null(validation.Problem);

        var values = validation.Values!;
        Assert.Equal(5, values.HorizonYears);
        Assert.Equal(0.025m, values.TerminalGrowthRate);
        Assert.Equal(0.20m, values.MarginOfSafety);

        Assert.Equal(
            [ValuationScenarioKind.Bear, ValuationScenarioKind.Base, ValuationScenarioKind.Bull],
            values.Scenarios.Select(scenario => scenario.Kind).ToArray());

        Assert.Equal(0.25m, values.Scenario(ValuationScenarioKind.Bear)!.Probability);
        Assert.Equal(22.5m, values.Scenario(ValuationScenarioKind.Base)!.PeerMultiple);
        Assert.Single(values.Peers);
        Assert.Equal("YUM", values.Peers[0].Symbol);
        Assert.Equal(64, values.Fingerprint.Length);
    }

    [Theory]
    [InlineData("horizonYears")]
    [InlineData("terminalGrowthRate")]
    [InlineData("marginOfSafety")]
    [InlineData("preferredEquity")]
    [InlineData("intangibles")]
    [InlineData("methodWeights.peerMultiple")]
    [InlineData("methodWeights.discountedCashFlow")]
    [InlineData("methodWeights.dividendDiscount")]
    [InlineData("scenarios[Base].probability")]
    [InlineData("scenarios[Base].growthRate")]
    [InlineData("scenarios[Base].discountRate")]
    [InlineData("scenarios[Base].peerMultiple")]
    [InlineData("scenarios[Base].dividendGrowthRate")]
    [InlineData("reason")]
    public void ABlankParameterIsRefusedAndNamed(string parameter)
    {
        var validation = ValuationAssumptionRules.Validate(Blank(parameter));

        Assert.False(validation.IsAccepted);
        Assert.Null(validation.Values);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == parameter);
    }

    [Fact]
    public void ABlankParameterIsNeverRecordedAsZero()
    {
        // The whole point of DEC-179 point 3: a missing preferred-equity figure is an absence, not a zero, so the set is
        // refused rather than recorded with a number nobody stated.
        var validation = ValuationAssumptionRules.Validate(Blank("preferredEquity"));

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "preferredEquity");
        Assert.Contains("zero", refusal.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AZeroPreferredEquityAndZeroIntangiblesAreAcceptedAsStatedZeros()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            PreferredEquity = 0m,
            Intangibles = 0m,
        });

        Assert.True(validation.IsAccepted);
        Assert.Equal(0m, validation.Values!.PreferredEquity);
        Assert.Equal(0m, validation.Values.Intangibles);
    }

    [Fact]
    public void ProbabilitiesThatDoNotSumToOneAreRefusedNamingTheSum()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios = [Scenario(ValuationScenarioKind.Bear, 0.30m), Scenario(ValuationScenarioKind.Base, 0.50m), Scenario(ValuationScenarioKind.Bull, 0.30m)],
        });

        Assert.False(validation.IsAccepted);

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "probabilities");
        Assert.Contains("1.100000", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ProbabilitiesInsideTheToleranceCountAsSummingToOne()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m),
                Scenario(ValuationScenarioKind.Base, 0.50005m),
                Scenario(ValuationScenarioKind.Bull, 0.24995m),
            ],
        });

        Assert.True(validation.IsAccepted);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(1.25)]
    public void AProbabilityOutsideZeroToOneIsRefusedWithItsOwnReason(double probability)
    {
        var value = (decimal)probability;

        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, value),
                Scenario(ValuationScenarioKind.Base, 1m - value),
                Scenario(ValuationScenarioKind.Bull, 0m),
            ],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "scenarios[Bear].probability" &&
            refusal.Reason.Contains("above 0 and at most 1", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(16)]
    public void AHorizonOutsideTheDocumentedBandIsRefusedWithItsOwnReason(int horizon)
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with { HorizonYears = horizon });

        Assert.False(validation.IsAccepted);

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "horizonYears");
        Assert.Contains("horizon", refusal.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ADiscountRateNotStrictlyAboveTheTerminalGrowthIsRefusedNamingBothRates()
    {
        // Equal is the boundary case: the terminal value divides by (r - g), so equality has no finite value.
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            TerminalGrowthRate = 0.10m,
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m, discountRate: 0.09m),
                Scenario(ValuationScenarioKind.Base, 0.50m, discountRate: 0.10m),
                Scenario(ValuationScenarioKind.Bull, 0.25m, discountRate: 0.11m),
            ],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "scenarios[Bear].discountRate" &&
            refusal.Reason.Contains("0.090000", StringComparison.Ordinal) &&
            refusal.Reason.Contains("0.100000", StringComparison.Ordinal));
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "scenarios[Base].discountRate");
        Assert.DoesNotContain(validation.Refusals, refusal => refusal.Parameter == "scenarios[Bull].discountRate");
    }

    [Fact]
    public void MethodWeightsThatDoNotSumToOneAreRefusedNamingTheSum()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            PeerMultipleWeight = 0.4m,
            DiscountedCashFlowWeight = 0.5m,
            DividendDiscountWeight = 0.3m,
        });

        Assert.False(validation.IsAccepted);

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "methodWeights");
        Assert.Contains("1.200000", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AMethodWeightOutsideZeroToOneIsRefusedWithItsOwnParameter()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            PeerMultipleWeight = 1.2m,
            DiscountedCashFlowWeight = -0.1m,
            DividendDiscountWeight = -0.1m,
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "methodWeights.peerMultiple");
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "methodWeights.discountedCashFlow");
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "methodWeights.dividendDiscount");
    }

    [Fact]
    public void TheWeightedWorkbookCaseIsAccepted()
    {
        // The sample workbook's PSA weighting: peer 0.7, DCF 0, DDM 0.3. A zero weight is a stated number, not an absence.
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            PeerMultipleWeight = 0.7m,
            DiscountedCashFlowWeight = 0m,
            DividendDiscountWeight = 0.3m,
        });

        Assert.True(validation.IsAccepted);
        Assert.Equal(0m, validation.Values!.DiscountedCashFlowWeight);
    }

    [Fact]
    public void AMissingScenarioKindIsNamedRatherThanInvented()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios = [Scenario(ValuationScenarioKind.Bear, 0.25m), Scenario(ValuationScenarioKind.Base, 0.75m)],
        });

        Assert.False(validation.IsAccepted);

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "scenarios");
        Assert.Contains("no Bull", refusal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ADuplicatedScenarioKindIsRefused()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m),
                Scenario(ValuationScenarioKind.Base, 0.50m),
                Scenario(ValuationScenarioKind.Bull, 0.25m),
                Scenario(ValuationScenarioKind.Bear, 0m),
            ],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "scenarios" &&
            refusal.Reason.Contains("Bear twice", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnknownScenarioKindIsRefusedNamingItsPosition()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios =
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m),
                Scenario(ValuationScenarioKind.Base, 0.50m),
                new("Neutral", 0.25m, 0.08m, 0.10m, 22.5m, 0.03m),
            ],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == "scenarios[2].kind");
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1)]
    [InlineData(1.5)]
    public void AMarginOutsideZeroToOneIsRefusedWithItsOwnReason(double margin)
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with { MarginOfSafety = (decimal)margin });

        Assert.False(validation.IsAccepted);

        var refusal = Assert.Single(validation.Refusals, refusal => refusal.Parameter == "marginOfSafety");
        Assert.Contains("maximum price", refusal.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("asOf")]
    [InlineData("multiple")]
    [InlineData("metric")]
    public void APeerReferenceMissingAFieldIsRefusedNamingIt(string field)
    {
        var peer = new ValuationAssumptionPeerDraft(
            "YUM",
            field == "metric" ? "P/SALES" : "P/E",
            field == "multiple" ? null : 22.5m,
            field == "source" ? null : "Broker consensus, 30 November 2026",
            field == "asOf" ? null : PeerDate,
            "Franchise mix differs.");

        var validation = ValuationAssumptionRules.Validate(Complete() with { Peers = [peer] });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal => refusal.Parameter == $"peers[0].{field}");
    }

    [Fact]
    public void APeerMultipleThatIsNotPositiveIsRefused()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Peers = [new("YUM", "P/E", 0m, "Broker consensus", PeerDate, null)],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "peers[0].multiple" &&
            refusal.Reason.Contains("positive", StringComparison.Ordinal));
    }

    [Fact]
    public void ADuplicatePeerReferenceIsRefusedNamingThePeer()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Peers =
            [
                new("YUM", "P/E", 22.5m, "Broker consensus", PeerDate, null),
                new("yum", "p/e", 24.0m, "Another screen", PeerDate, null),
            ],
        });

        Assert.False(validation.IsAccepted);
        Assert.Contains(validation.Refusals, refusal =>
            refusal.Parameter == "peers" &&
            refusal.Reason.Contains("YUM", StringComparison.Ordinal));
    }

    [Fact]
    public void APeersCaveatTravelsVerbatimAndItsDateIsADate()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with
        {
            Peers =
            [
                new("WING", "p/ffo", 31.25m, "Company filings, FY2026", PeerDate.AddHours(17), "  Wingstop has higher growth; franchise mix differs.  "),
            ],
        });

        Assert.True(validation.IsAccepted);

        var peer = Assert.Single(validation.Values!.Peers);
        Assert.Equal("WING", peer.Symbol);
        Assert.Equal("P/FFO", peer.Metric);
        Assert.Equal("Wingstop has higher growth; franchise mix differs.", peer.Caveat);
        Assert.Equal(PeerDate, peer.AsOf);
        Assert.Equal(TimeSpan.Zero, peer.AsOf.TimeOfDay);
    }

    [Fact]
    public void ANoReasonWriteIsRefusedAndTheReasonIsTheFirstRefusal()
    {
        var validation = ValuationAssumptionRules.Validate(Complete() with { Reason = "  " });

        Assert.False(validation.IsAccepted);
        Assert.Equal("reason", validation.Refusals[0].Parameter);
        Assert.Equal(validation.Refusals[0].Reason, validation.Problem);
    }

    [Fact]
    public void TheFingerprintNamesTheContentAndNotTheVersionOrTheReason()
    {
        var first = ValuationAssumptionRules.Validate(Complete(reason: "Initial statement")).Values!;
        var sameNumberAnotherReason = ValuationAssumptionRules.Validate(Complete(reason: "Restated after the 10-K")).Values!;
        var changedNumber = ValuationAssumptionRules.Validate(Complete() with { MarginOfSafety = 0.25m }).Values!;

        Assert.Equal(first.Fingerprint, sameNumberAnotherReason.Fingerprint);
        Assert.NotEqual(first.Fingerprint, changedNumber.Fingerprint);
    }

    [Fact]
    public void TheFingerprintDoesNotDependOnTheOrderTheScenariosOrPeersArriveIn()
    {
        var ordered = ValuationAssumptionRules.Validate(Complete()).Values!;

        var shuffled = ValuationAssumptionRules.Validate(Complete() with
        {
            Scenarios = [.. Complete().Scenarios!.Reverse()],
            Peers =
            [
                new("QSR", "P/E", 18.0m, "Broker consensus", PeerDate, null),
                new("YUM", "P/E", 22.5m, "Broker consensus", PeerDate, null),
            ],
        }).Values!;

        var inOrder = ValuationAssumptionRules.Validate(Complete() with
        {
            Peers =
            [
                new("YUM", "P/E", 22.5m, "Broker consensus", PeerDate, null),
                new("QSR", "P/E", 18.0m, "Broker consensus", PeerDate, null),
            ],
        }).Values!;

        Assert.Equal(inOrder.Fingerprint, shuffled.Fingerprint);
        Assert.NotEqual(ordered.Fingerprint, shuffled.Fingerprint);
    }

    private static ValuationAssumptionDraft Complete(string reason = "Initial statement") =>
        new(
            HorizonYears: 5,
            TerminalGrowthRate: 0.025m,
            MarginOfSafety: 0.20m,
            PreferredEquity: 0m,
            Intangibles: 0m,
            PeerMultipleWeight: 0.4m,
            DiscountedCashFlowWeight: 0.4m,
            DividendDiscountWeight: 0.2m,
            Scenarios:
            [
                Scenario(ValuationScenarioKind.Bear, 0.25m, growthRate: 0.02m),
                Scenario(ValuationScenarioKind.Base, 0.50m, growthRate: 0.08m),
                Scenario(ValuationScenarioKind.Bull, 0.25m, growthRate: 0.15m),
            ],
            Peers: [new("YUM", "P/E", 22.5m, "Broker consensus", PeerDate, "Franchise mix differs.")],
            Reason: reason);

    private static ValuationAssumptionScenarioDraft Scenario(
        ValuationScenarioKind kind,
        decimal probability,
        decimal growthRate = 0.08m,
        decimal discountRate = 0.10m,
        decimal peerMultiple = 22.5m,
        decimal dividendGrowthRate = 0.03m) =>
        new(kind.ToString(), probability, growthRate, discountRate, peerMultiple, dividendGrowthRate);

    private static ValuationAssumptionDraft Blank(string parameter)
    {
        var complete = Complete();

        return parameter switch
        {
            "horizonYears" => complete with { HorizonYears = null },
            "terminalGrowthRate" => complete with { TerminalGrowthRate = null },
            "marginOfSafety" => complete with { MarginOfSafety = null },
            "preferredEquity" => complete with { PreferredEquity = null },
            "intangibles" => complete with { Intangibles = null },
            "methodWeights.peerMultiple" => complete with { PeerMultipleWeight = null },
            "methodWeights.discountedCashFlow" => complete with { DiscountedCashFlowWeight = null },
            "methodWeights.dividendDiscount" => complete with { DividendDiscountWeight = null },
            "reason" => complete with { Reason = null },
            _ => complete with
            {
                Scenarios = complete.Scenarios!
                    .Select(scenario => scenario.Kind == "Base" ? BlankScenario(scenario, parameter) : scenario)
                    .ToArray(),
            },
        };
    }

    private static ValuationAssumptionScenarioDraft BlankScenario(
        ValuationAssumptionScenarioDraft scenario,
        string parameter) =>
        parameter switch
        {
            "scenarios[Base].probability" => scenario with { Probability = null },
            "scenarios[Base].growthRate" => scenario with { GrowthRate = null },
            "scenarios[Base].discountRate" => scenario with { DiscountRate = null },
            "scenarios[Base].peerMultiple" => scenario with { PeerMultiple = null },
            "scenarios[Base].dividendGrowthRate" => scenario with { DividendGrowthRate = null },
            _ => throw new ArgumentOutOfRangeException(nameof(parameter), parameter, "Not a scenario parameter."),
        };
}
