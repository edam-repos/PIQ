using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0133</c> and <c>DEC-106</c>: the concentration is computed over recorded sectors on a stated equal-weight
/// basis, the unclassified group is counted and can breach, a group exactly at the limit does not breach, the limit is
/// clamped to the platform's bounds, and the result is fingerprinted from the members and the served slices.
/// </summary>
public sealed class SectorConcentrationCalculatorTests
{
    [Fact]
    public void EqualWeightedSectorsDecideTheBreachesAgainstTheLimit()
    {
        var members = new[]
        {
            Member("AAA", "Technology"),
            Member("BBB", "Technology"),
            Member("CCC", "Energy"),
            Member("DDD", "Health Care"),
        };

        var concentration = SectorConcentrationCalculator.Compute(members, limitPercent: 30m);

        Assert.Equal(4, concentration.CohortSize);
        Assert.Equal(30m, concentration.LimitPercent);
        Assert.Equal(1, concentration.BreachCount);

        var technology = concentration.Sectors[0];
        Assert.Equal("Technology", technology.Sector);
        Assert.True(technology.IsClassified);
        Assert.Equal(2, technology.Members);
        Assert.Equal(50m, technology.WeightPercent);
        Assert.True(technology.ExceedsLimit);
        Assert.Equal(new[] { "AAA", "BBB" }, technology.Symbols);

        Assert.Equal(3, concentration.Sectors.Count);
        Assert.All(concentration.Sectors.Skip(1), slice => Assert.False(slice.ExceedsLimit));
        Assert.All(concentration.Sectors.Skip(1), slice => Assert.Equal(25m, slice.WeightPercent));
    }

    [Fact]
    public void TheUnclassifiedGroupIsCountedAndCanBreachTheLimit()
    {
        var members = new[]
        {
            Member("AAA", "Technology"),
            Member("BBB", "Technology"),
            Member("CCC", "  "),
            Member("DDD", string.Empty),
        };

        var concentration = SectorConcentrationCalculator.Compute(members, limitPercent: 40m);

        Assert.Equal(2, concentration.BreachCount);

        var unclassified = concentration.Sectors.Single(slice => slice.Sector == "Unclassified");
        Assert.False(unclassified.IsClassified);
        Assert.Equal(2, unclassified.Members);
        Assert.Equal(50m, unclassified.WeightPercent);
        Assert.True(unclassified.ExceedsLimit);

        // Nothing was dropped: every member is in exactly one slice.
        Assert.Equal(concentration.CohortSize, concentration.Sectors.Sum(slice => slice.Members));
    }

    [Fact]
    public void ASectorExactlyAtTheLimitDoesNotBreachIt()
    {
        var members = new[]
        {
            Member("AAA", "Technology"),
            Member("BBB", "Energy"),
            Member("CCC", "Health Care"),
            Member("DDD", "Utilities"),
        };

        var concentration = SectorConcentrationCalculator.Compute(members, limitPercent: 25m);

        Assert.Equal(4, concentration.Sectors.Count);
        Assert.All(concentration.Sectors, slice => Assert.Equal(25m, slice.WeightPercent));
        Assert.All(concentration.Sectors, slice => Assert.False(slice.ExceedsLimit));
        Assert.Equal(0, concentration.BreachCount);
    }

    [Theory]
    [InlineData(-10, 1)]
    [InlineData(0, 1)]
    [InlineData(500, 100)]
    public void TheLimitIsClampedIntoThePlatformsBounds(int requested, int expected)
    {
        var concentration = SectorConcentrationCalculator.Compute(
            [Member("AAA", "Technology"), Member("BBB", "Energy")],
            requested);

        Assert.Equal((decimal)expected, concentration.LimitPercent);
    }

    [Fact]
    public void AnEmptyCohortIsANamedAbsenceRatherThanZeroPercent()
    {
        var concentration = SectorConcentrationCalculator.Compute([]);

        Assert.Equal(0, concentration.CohortSize);
        Assert.Empty(concentration.Sectors);
        Assert.Equal(0, concentration.BreachCount);
        Assert.NotNull(concentration.Note);
        Assert.Contains("empty cohort", concentration.Note, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(64, concentration.EvidenceFingerprint.Length);
    }

    [Fact]
    public void EveryResultStatesItsWeightBasis()
    {
        var concentration = SectorConcentrationCalculator.Compute([Member("AAA", "Technology")]);

        Assert.Equal(SectorConcentrationCalculator.EqualWeightBasis, concentration.WeightBasis);
        Assert.Contains("Equal weight", concentration.WeightBasis, StringComparison.Ordinal);
        Assert.Contains("not a portfolio concentration", concentration.WeightBasis, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFingerprintIsStableAndChangesWithARecordedSector()
    {
        var members = new[] { Member("AAA", "Technology"), Member("BBB", "Energy") };

        var first = SectorConcentrationCalculator.Compute(members);
        var second = SectorConcentrationCalculator.Compute(members);

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);

        var changed = new[] { Member("AAA", "Technology"), Member("BBB", "Utilities") };
        var third = SectorConcentrationCalculator.Compute(changed);

        Assert.NotEqual(first.EvidenceFingerprint, third.EvidenceFingerprint);
    }

    [Fact]
    public void SlicesAreOrderedHeaviestFirstThenBySectorName()
    {
        var members = new[]
        {
            Member("AAA", "Utilities"),
            Member("BBB", "Energy"),
            Member("CCC", "Energy"),
            Member("DDD", "Energy"),
        };

        var concentration = SectorConcentrationCalculator.Compute(members);

        Assert.Equal("Energy", concentration.Sectors[0].Sector);
        Assert.Equal("Utilities", concentration.Sectors[1].Sector);
    }

    private static RecordedCohortMember Member(string symbol, string sector) =>
        new(Guid.NewGuid(), symbol, sector);
}
