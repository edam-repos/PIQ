using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves <c>WI-0059</c>'s one numeric rule: a recorded score is healthy at 75 and above, a warning from 50 to 74,
/// critical below 50 — and an absent score is none of those. The boundaries are asserted exactly where an off-by-one
/// would be invisible (49/50 and 74/75), which is why the rule lives in a package-free type rather than a view
/// (<c>DEC-061</c>).
/// </summary>
public sealed class PiqScoreScaleTests
{
    [Theory]
    [InlineData(0, PiqScoreTone.Critical)]
    [InlineData(49, PiqScoreTone.Critical)]
    [InlineData(49.99, PiqScoreTone.Critical)]
    [InlineData(50, PiqScoreTone.Caution)]
    [InlineData(62, PiqScoreTone.Caution)]
    [InlineData(74, PiqScoreTone.Caution)]
    [InlineData(74.99, PiqScoreTone.Caution)]
    [InlineData(75, PiqScoreTone.Healthy)]
    [InlineData(100, PiqScoreTone.Healthy)]
    public void EveryScoreFallsInTheBandTheRecordedValueNames(double score, PiqScoreTone expected)
    {
        Assert.Equal(expected, PiqScoreScale.ToneFor((decimal)score));
    }

    [Fact]
    public void AnAbsentScoreIsUnknownRatherThanCritical()
    {
        // Null is not zero: rendering 0 in its place would claim the thesis was measured and found wanting (DEC-044).
        Assert.Equal(PiqScoreTone.Unknown, PiqScoreScale.ToneFor(null));
        Assert.NotEqual(PiqScoreTone.Critical, PiqScoreScale.ToneFor(null));
        Assert.Equal("piq-tone-unknown", PiqScoreScale.CssClass(PiqScoreTone.Unknown));
    }

    [Fact]
    public void EachToneCarriesItsOwnClassAndLabel()
    {
        var tones = Enum.GetValues<PiqScoreTone>();

        Assert.Equal(tones.Length, tones.Select(PiqScoreScale.CssClass).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(tones.Length, tones.Select(PiqScoreScale.Label).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("piq-tone-healthy", PiqScoreScale.CssClass(PiqScoreTone.Healthy));
        Assert.Equal("piq-tone-caution", PiqScoreScale.CssClass(PiqScoreTone.Caution));
        Assert.Equal("piq-tone-critical", PiqScoreScale.CssClass(PiqScoreTone.Critical));
    }

    [Fact]
    public void TheFloorsAreTheOnesTheItemStates()
    {
        Assert.Equal(75m, PiqScoreScale.HealthyFloor);
        Assert.Equal(50m, PiqScoreScale.CautionFloor);
    }
}
