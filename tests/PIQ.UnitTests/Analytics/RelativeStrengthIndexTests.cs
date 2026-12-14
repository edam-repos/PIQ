using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.11</c> (<c>WI-0262</c>): the 14-session relative strength index over recorded closes — its two edges and the
/// series too short to carry one.
/// </summary>
public sealed class RelativeStrengthIndexTests
{
    [Fact]
    public void AFallingAndARisingSeriesAreTheIndexesTwoEdges()
    {
        var rising = Enumerable.Range(1, 15).Select(value => (decimal)value).ToArray();
        var falling = Enumerable.Range(1, 15).Reverse().Select(value => (decimal)value).ToArray();

        Assert.Equal(100m, RelativeStrengthIndexCalculator.Compute(rising));
        Assert.Equal(0m, RelativeStrengthIndexCalculator.Compute(falling));
    }

    [Fact]
    public void AnEvenlyMixedSeriesIsFifty()
    {
        // Seven gains of one and seven losses of one: relative strength 1, so the index is 50 exactly.
        var closes = new decimal[] { 10, 11, 10, 11, 10, 11, 10, 11, 10, 11, 10, 11, 10, 11, 10 };

        Assert.Equal(50m, RelativeStrengthIndexCalculator.Compute(closes));
    }

    [Fact]
    public void AFlatSeriesIsNeitherOverboughtNorOversold()
    {
        var flat = Enumerable.Repeat(42m, 20).ToArray();

        Assert.Equal(50m, RelativeStrengthIndexCalculator.Compute(flat));
    }

    [Fact]
    public void ASeriesTooShortToCarryAnIndexIsAbsent()
    {
        Assert.Null(RelativeStrengthIndexCalculator.Compute([1m, 2m, 3m]));
        Assert.Null(RelativeStrengthIndexCalculator.Compute(Enumerable.Range(1, 14).Select(value => (decimal)value).ToArray()));
    }
}
