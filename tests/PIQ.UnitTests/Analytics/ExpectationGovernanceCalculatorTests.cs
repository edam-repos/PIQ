using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Guards WI-0026's acceptance criteria: the scenarios are derived from the latest recorded measure only, the
/// dispersion has a floor so an agreeing set of expectations still carries a range, the resolved share and realised
/// variance are computed from the documented predicates, an unassessable record reports itself rather than zeroes,
/// and the evidence fingerprint is reproducible and changes when a recorded fact does.
/// </summary>
public sealed class ExpectationGovernanceCalculatorTests
{
    [Fact]
    public void NoExpectation_IsNotAssessable_AndNamesWhatWasMissing()
    {
        var result = ExpectationGovernanceCalculator.Compute([]);

        Assert.False(result.IsAssessable);
        Assert.Equal(string.Empty, result.ExpectationType);
        Assert.Equal(0m, result.Anchor);
        Assert.Equal(0m, result.Dispersion);
        Assert.Null(result.Bear);
        Assert.Null(result.Base);
        Assert.Null(result.Bull);
        Assert.Null(result.RealisedVariancePercent);
        Assert.Equal(0m, result.ResolvedSharePercent);
        Assert.Equal(0, result.ExpectationCount);
        Assert.Equal(0, result.ResolvedCount);
        Assert.Empty(result.Evidence);
        Assert.Contains("no expectation", result.Rationale, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("required", result.Rationale, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(64, result.EvidenceFingerprint.Length);
    }

    [Fact]
    public void NullExpectations_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => ExpectationGovernanceCalculator.Compute(null!));
    }

    [Fact]
    public void SingleExpectation_FloorsTheDispersionToFivePercentOfTheAnchor_AndOrdersEveryBand()
    {
        var result = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        Assert.True(result.IsAssessable);
        Assert.Equal("Revenue", result.ExpectationType);
        Assert.Equal(1, result.ExpectationCount);

        // One value has no dispersion at all; the floor is 5% of |100| = 5, and that is what the record carries.
        Assert.Equal(100m, result.Anchor);
        Assert.Equal(5m, result.Dispersion);

        Assert.Equal(100m, result.Base!.Value);
        Assert.Equal(97.5m, result.Base.LowerBound);
        Assert.Equal(102.5m, result.Base.UpperBound);

        Assert.Equal(110m, result.Bull!.Value);
        Assert.Equal(107.5m, result.Bull.LowerBound);
        Assert.Equal(112.5m, result.Bull.UpperBound);

        Assert.Equal(90m, result.Bear!.Value);
        Assert.Equal(87.5m, result.Bear.LowerBound);
        Assert.Equal(92.5m, result.Bear.UpperBound);

        AssertScenarioOrdered(result.Bear);
        AssertScenarioOrdered(result.Base);
        AssertScenarioOrdered(result.Bull);
        Assert.True(result.Bear.Value < result.Base.Value && result.Base.Value < result.Bull.Value);
        Assert.Contains(result.Evidence, line => line.StartsWith("Base |", StringComparison.Ordinal));
    }

    [Fact]
    public void ThreeHandComputedValues_ProduceTheExactAnchorDispersionAndScenarios()
    {
        var result = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 110m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 120m, 0m, "Open", new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        // mean(100, 110, 120) = 110; population sigma = sqrt(200 / 3) = 8.164966 -> 8.16, above the 5.5 floor.
        Assert.Equal(110m, result.Anchor);
        Assert.Equal(8.16m, result.Dispersion);

        // Base = anchor with a 0.5-sigma band: 110 +/- 4.08.
        Assert.Equal(110m, result.Base!.Value);
        Assert.Equal(105.92m, result.Base.LowerBound);
        Assert.Equal(114.08m, result.Base.UpperBound);

        // Bull = anchor + 2 sigma = 126.32, band +/- 4.08.
        Assert.Equal(126.32m, result.Bull!.Value);
        Assert.Equal(122.24m, result.Bull.LowerBound);
        Assert.Equal(130.4m, result.Bull.UpperBound);

        // Bear = anchor - 2 sigma = 93.68, band +/- 4.08.
        Assert.Equal(93.68m, result.Bear!.Value);
        Assert.Equal(89.6m, result.Bear.LowerBound);
        Assert.Equal(97.76m, result.Bear.UpperBound);

        Assert.Equal(3, result.ExpectationCount);
        Assert.Equal(0, result.ResolvedCount);
        Assert.Equal(0m, result.ResolvedSharePercent);
        Assert.Null(result.RealisedVariancePercent);
        Assert.Equal(6, result.Evidence.Count);
    }

    [Fact]
    public void MixedTypes_AnalyseOnlyTheLatestRecordedMeasure_WithDatesTiedByTypeOrdinal()
    {
        var result = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 200m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Earnings", 5m, 0m, "Open", new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        // The latest record (2025-03-01) is an Earnings expectation: only Earnings is analysed, never the two
        // Revenue records sitting behind it.
        Assert.Equal("Earnings", result.ExpectationType);
        Assert.Equal(1, result.ExpectationCount);
        Assert.Equal(5m, result.Anchor);
        Assert.Equal(0.25m, result.Dispersion);
        Assert.Equal(5m, result.Base!.Value);
        Assert.Equal(5.5m, result.Bull!.Value);
        Assert.Equal(4.5m, result.Bear!.Value);

        var tied = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 10m, 0m, "Open", new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Earnings", 20m, 0m, "Open", new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        // Same instant: the ordinal-smaller type name wins the tie, so the choice is reproducible.
        Assert.Equal("Earnings", tied.ExpectationType);
    }

    [Fact]
    public void ResolvedShareAndRealisedVariance_AreComputedFromTheRecordedOutcomes()
    {
        var result = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 110m, "Realized", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 200m, 180m, "Missed", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 100m, 0m, "Open", new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 100m, 0m, string.Empty, new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 100m, 50m, "Pending", new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        Assert.Equal(120m, result.Anchor);
        Assert.Equal(40m, result.Dispersion);
        Assert.Equal(5, result.ExpectationCount);

        // Resolved: the two records carrying a non-zero actual, plus the one whose actual is non-zero even though
        // its status still reads Pending. "Open" and the empty status have no outcome at all.
        Assert.Equal(3, result.ResolvedCount);
        Assert.Equal(60m, result.ResolvedSharePercent);

        // Variances: (110-100)/100 = 10%, (180-200)/200 = -10%, (50-100)/100 = -50%; mean = -50/3 = -16.67%.
        Assert.Equal(-16.67m, result.RealisedVariancePercent);
    }

    [Fact]
    public void ZeroExpectedValue_IsExcludedFromTheRealisedVariance()
    {
        var result = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 0m, 5m, "Realized", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 100m, 120m, "Realized", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        Assert.Equal(2, result.ResolvedCount);
        Assert.Equal(100m, result.ResolvedSharePercent);

        // Only the non-zero expected value contributes: (120-100)/100 = 20%.
        Assert.Equal(20m, result.RealisedVariancePercent);

        var zeroBaseOnly = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 0m, 5m, "Realized", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        Assert.True(zeroBaseOnly.IsAssessable);
        Assert.Equal(1, zeroBaseOnly.ResolvedCount);
        Assert.Null(zeroBaseOnly.RealisedVariancePercent);
    }

    [Fact]
    public void EvidenceFingerprint_IsStableForUnchangedEvidence_AndChangesWithTheActualValue()
    {
        var created = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var first = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 110m, "Realized", created),
            MakeExpectation("Revenue", 120m, 0m, "Open", created.AddDays(30)),
        ]);
        var again = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 110m, "Realized", created),
            MakeExpectation("Revenue", 120m, 0m, "Open", created.AddDays(30)),
        ]);
        var changed = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 100m, 111m, "Realized", created),
            MakeExpectation("Revenue", 120m, 0m, "Open", created.AddDays(30)),
        ]);

        Assert.Equal(first.EvidenceFingerprint, again.EvidenceFingerprint);
        Assert.NotEqual(first.EvidenceFingerprint, changed.EvidenceFingerprint);
        Assert.Equal(64, first.EvidenceFingerprint.Length);
        Assert.All(first.EvidenceFingerprint, character => Assert.True(char.IsAsciiHexDigitLower(character)));
    }

    [Fact]
    public void DispersionFloor_IsTheMinimumDispersionPercentOfTheAnchor_AndIsAppliedOnlyBelowIt()
    {
        var atTheFloor = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 95m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 105m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);
        var belowTheFloor = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 95.1m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 104.9m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);
        var aboveTheFloor = ExpectationGovernanceCalculator.Compute(
        [
            MakeExpectation("Revenue", 94m, 0m, "Open", new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeExpectation("Revenue", 106m, 0m, "Open", new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
        ]);

        Assert.Equal(5m, ExpectationGovernanceCalculator.MinimumDispersionPercent);

        // sigma(95, 105) = 5.00 and the floor is 5.00: the measured dispersion survives.
        Assert.Equal(5m, atTheFloor.Dispersion);

        // sigma(95.1, 104.9) = 4.90, below the 5.00 floor: the floor is what the record carries.
        Assert.Equal(5m, belowTheFloor.Dispersion);

        // sigma(94, 106) = 6.00, above the floor: the floor is not a clamp.
        Assert.Equal(6m, aboveTheFloor.Dispersion);
    }

    private static void AssertScenarioOrdered(ExpectationScenario scenario)
    {
        Assert.True(scenario.LowerBound <= scenario.Value);
        Assert.True(scenario.Value <= scenario.UpperBound);
    }

    private static ExpectationRecord MakeExpectation(
        string expectationType,
        decimal expectedValue,
        decimal actualValue,
        string status,
        DateTime createdDate) =>
        new()
        {
            CreatedDate = createdDate,
            ExpectationType = expectationType,
            ExpectedValue = expectedValue,
            ActualValue = actualValue,
            Variance = actualValue - expectedValue,
            Status = status,
        };

    [Fact]
    public void AnAllZeroExpectationSet_CollapsesOntoTheAnchor_AndSaysSo()
    {
        // WAVE-5.2 (WI-0304, DEC-191): at a zero anchor the 5% floor is zero, so the scenarios collapse instead of a
        // fabricated scale — and the read states the degeneration rather than serving a silent zero-width band.
        var records = new[]
        {
            new ExpectationRecord { CreatedDate = When(0), ExpectationType = "PriceTarget", ExpectedValue = 0m },
            new ExpectationRecord { CreatedDate = When(1), ExpectationType = "PriceTarget", ExpectedValue = 0m },
        };

        var result = ExpectationGovernanceCalculator.Compute(records);

        Assert.True(result.IsAssessable);
        Assert.Equal(0m, result.Anchor);
        Assert.Equal(0m, result.Dispersion);
        Assert.All(new[] { result.Bear!, result.Base!, result.Bull! }, scenario =>
        {
            Assert.Equal(0m, scenario.Value);
            Assert.Equal(0m, scenario.LowerBound);
            Assert.Equal(0m, scenario.UpperBound);
        });
        Assert.Contains("anchor is zero", result.Rationale, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("collapse", result.Rationale, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AZeroAnchor_KeepsTheRecordedSpreadRatherThanFabricatingOne()
    {
        var records = new[]
        {
            new ExpectationRecord { CreatedDate = When(0), ExpectationType = "PriceTarget", ExpectedValue = 0m },
            new ExpectationRecord { CreatedDate = When(1), ExpectationType = "PriceTarget", ExpectedValue = 10m },
            new ExpectationRecord { CreatedDate = When(2), ExpectationType = "PriceTarget", ExpectedValue = -10m },
        };

        var result = ExpectationGovernanceCalculator.Compute(records);

        Assert.True(result.IsAssessable);
        Assert.Equal(0m, result.Anchor);
        Assert.True(result.Dispersion > 0m);
        Assert.Contains("anchor is zero", result.Rationale, StringComparison.OrdinalIgnoreCase);
        Assert.True(result.Base!.LowerBound < result.Base.Value);
        Assert.True(result.Base.UpperBound > result.Base.Value);
    }

    private static DateTime When(int days) => new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc).AddDays(days);
}