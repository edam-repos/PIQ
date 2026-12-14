using System.Reflection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.6</c> (<c>WI-0250</c>, <c>DEC-185</c>): the maximum price as <c>composite × (1 − margin)</c> at the recorded
/// weighted value and at each scenario, the last close and the distance served as a distance with its direction as a word, the
/// margin refused outside <c>(0, 1)</c>, the document's bands carried as text rather than applied, and the disclosure that every
/// valuation answer carries.
/// </summary>
/// <remarks>
/// Every number is checkable by hand against the example <c>WAVE-4.5</c> already recorded: a weighted value of <b>491.7153</b>
/// at an authored margin of 20% gives <b>393.3722</b>; the bear, base and bull composites 400 / 491.7153 / 600 give 320.0000 /
/// 393.3722 / 480.0000. Against a last close of 400 the maximum price sits <b>6.6278</b> below it — <b>1.6570%</b> — and the
/// answer must call that a distance, never a signal.
/// </remarks>
public sealed class ValuationMaximumPriceTests
{
    [Fact]
    public void TheHeadlineIsTheWeightedValueLessTheAuthoredMargin()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        // 491.7153 × (1 − 0.20) = 393.37224, rounded once at four decimals.
        Assert.Equal(393.3722m, model.MaximumPrice);
        Assert.Equal(491.7153m, model.WeightedValue);
        Assert.Equal(0.20m, model.MarginOfSafety);
        Assert.True(model.IsAssessable);
        Assert.Null(model.Refusal);
    }

    [Fact]
    public void EveryScenarioCarriesItsOwnCompositeAndPrice()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        // 400 × 0.8 = 320.0000; 491.7153 × 0.8 = 393.3722; 600 × 0.8 = 480.0000.
        Assert.Equal(3, model.Scenarios.Count);
        Assert.Equal(
            [ValuationScenarioKind.Bear, ValuationScenarioKind.Base, ValuationScenarioKind.Bull],
            model.Scenarios.Select(scenario => scenario.Kind).ToArray());
        Assert.Equal(320.0000m, model.Scenarios[0].MaximumPrice);
        Assert.Equal(491.7153m, model.Scenarios[1].Composite);
        Assert.Equal(393.3722m, model.Scenarios[1].MaximumPrice);
        Assert.Equal(480.0000m, model.Scenarios[2].MaximumPrice);
        Assert.All(model.Scenarios, scenario => Assert.Equal(
            Math.Round(scenario.Composite * 0.8m, 4, MidpointRounding.AwayFromZero),
            scenario.MaximumPrice));
    }

    [Fact]
    public void TheMaximumPriceIsRoundedOnceAtFourDecimals()
    {
        // 491.7153 × 0.75 = 368.786475: the midpoint rounds away from zero, once, at the served precision.
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { MarginOfSafety = 0.25m });

        Assert.Equal(368.7865m, model.MaximumPrice);
        Assert.Equal(368.7865m, Math.Round(model.MaximumPrice!.Value, 4));
    }

    [Fact]
    public void ADistanceBelowIsServedAsADistanceWithTheDirectionAsAWord()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        // 393.3722 − 400 = −6.6278, and −6.6278 ÷ 400 × 100 = −1.65695% → 1.6570% below.
        Assert.Equal(400m, model.LastClose);
        Assert.Equal(-6.6278m, model.DistanceAmount);
        Assert.Equal(-1.6570m, model.DistancePercent);
        Assert.Equal(ValuationMaximumPriceCalculator.DirectionBelow, model.DistanceDirection);
        Assert.Contains("distance", model.DistanceStatement, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not a signal", model.DistanceStatement, StringComparison.Ordinal);
        Assert.Contains("below", model.DistanceStatement, StringComparison.Ordinal);
    }

    [Fact]
    public void ADistanceAboveIsServedTheSameWay()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { LastClose = 350m });

        // 393.3722 − 350 = 43.3722, and 43.3722 ÷ 350 × 100 = 12.392057…% → 12.3921% above.
        Assert.Equal(43.3722m, model.DistanceAmount);
        Assert.Equal(12.3921m, model.DistancePercent);
        Assert.Equal(ValuationMaximumPriceCalculator.DirectionAbove, model.DistanceDirection);
        Assert.Contains("above", model.DistanceStatement, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSameTwoNumbersAreLevel()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { LastClose = 393.3722m });

        Assert.Equal(0m, model.DistanceAmount);
        Assert.Equal(0m, model.DistancePercent);
        Assert.Equal(ValuationMaximumPriceCalculator.DirectionLevel, model.DistanceDirection);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(-0.1)]
    public void AMarginOutsideZeroAndOneIsRefusedAndNamesIt(double margin)
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { MarginOfSafety = (decimal)margin });

        Assert.False(model.IsAssessable);
        Assert.Null(model.MaximumPrice);
        Assert.NotNull(model.Refusal);
        Assert.Contains("outside (0, 1)", model.Refusal, StringComparison.Ordinal);
        Assert.Empty(model.Scenarios);
    }

    [Fact]
    public void AnUnreadableMarginIsRefusedRatherThanSupplied()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { MarginOfSafety = null });

        Assert.False(model.IsAssessable);
        Assert.Null(model.MaximumPrice);
        Assert.Contains("never computed from a margin the platform supplied", model.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAbsentWeightedValueIsAnAbsenceNotAZero()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { WeightedValue = null });

        Assert.False(model.IsAssessable);
        Assert.Null(model.MaximumPrice);
        Assert.Empty(model.Scenarios);
        Assert.Contains("absent value is not a zero", model.Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void AnAbsentCloseLeavesTheDistanceAbsentWithItsReason()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example() with { LastClose = null, LastSession = null });

        // The maximum price is still the arithmetic; only the distance is absent, and it says so rather than serving zero.
        Assert.True(model.IsAssessable);
        Assert.Equal(393.3722m, model.MaximumPrice);
        Assert.Null(model.DistanceAmount);
        Assert.Null(model.DistancePercent);
        Assert.Null(model.DistanceDirection);
        Assert.Contains("absent rather than zero", model.DistanceStatement, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDocumentBandsAreTextAndNoNumericBandIsServed()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        Assert.Contains("10–15%", model.Guidance, StringComparison.Ordinal);
        Assert.Contains("25–35%", model.Guidance, StringComparison.Ordinal);
        Assert.Contains("guidance", model.Guidance, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("never a default", model.Guidance, StringComparison.Ordinal);

        // A band is a sentence, not a number: no property of the answer is a decimal whose name says guidance or band.
        var numeric = typeof(ValuationMaximumPriceModel).GetProperties()
            .Where(property => property.PropertyType == typeof(decimal) || property.PropertyType == typeof(decimal?));

        Assert.DoesNotContain(numeric, property =>
            property.Name.Contains("Guidance", StringComparison.OrdinalIgnoreCase) ||
            property.Name.Contains("Band", StringComparison.OrdinalIgnoreCase));

        // And the constant itself is a string, so a caller cannot read a low and a high bound out of it.
        Assert.Equal(typeof(string), typeof(ValuationMaximumPriceCalculator)
            .GetField(nameof(ValuationMaximumPriceCalculator.GuidanceBands))!.FieldType);
    }

    [Fact]
    public void TheDisclosureNamesWhoseNumbersTheseAreAndThatNothingIsRecommended()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        Assert.Contains("multiplication of the analyst's own inputs", model.Disclosure, StringComparison.Ordinal);
        Assert.Contains("recommends nothing", model.Disclosure, StringComparison.Ordinal);
        Assert.Equal(ValuationMaximumPriceCalculator.Disclosure, model.Disclosure);
    }

    [Fact]
    public void TheSetAndVersionThatAuthoredTheMarginTravelWithTheAnswer()
    {
        var model = ValuationMaximumPriceCalculator.Compute(Example());

        Assert.Contains("version 2", model.Basis, StringComparison.Ordinal);
        Assert.Contains("9f2c4a1d5b7e", model.Basis, StringComparison.Ordinal);
    }

    [Fact]
    public void NoFieldOfAValuationAnswerIsNamedTargetRecommendationOrRating()
    {
        // A contract fact: the payload may carry a maximum price and a distance, and may not name a target, a recommendation or
        // a rating — the charter's non-goal made checkable (DEC-111, DEC-173, DEC-185 point 2). WAVE-4.8 (WI-0255) added one
        // exception with its own rule: a third-party figure may be named only as an *external* target, so the word "target"
        // never appears without the word that says whose number it is.
        foreach (var type in new[]
                 {
                     typeof(ValuationMaximumPriceModel),
                     typeof(ValuationScenarioMaximumPrice),
                     typeof(ValuationScenarioComposite),
                     typeof(ValuationMaximumPriceInputs),
                     typeof(ValuationAssessmentRead),
                     typeof(ValuationAssessmentModel),
                     typeof(PIQ.Application.Analytics.ExternalTargetModel),
                 })
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.DoesNotContain("recommendation", property.Name, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("rating", property.Name, StringComparison.OrdinalIgnoreCase);

                if (property.Name.Contains("target", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.Contains("external", property.Name, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Fact]
    public void EveryValuationAnswerCarriesADisclosureField()
    {
        // The read is built without an assessment in this fact; the disclosure is still required, so a caller never has to
        // infer from a note whether the platform stands behind a number.
        var read = new ValuationAssessmentRead(
            Guid.NewGuid(),
            "TEST",
            null,
            "No assessment is recorded.",
            "note",
            null,
            null,
            ValuationComparisonCalculator.Absent("No assessment is recorded."),
            new ExternalTargetModel(false, null, null, null, "External", null),
            ValuationMaximumPriceCalculator.Disclosure);

        Assert.False(string.IsNullOrWhiteSpace(read.Disclosure));
        Assert.Contains("recommends nothing", read.Disclosure, StringComparison.Ordinal);
        Assert.Equal(
            typeof(string),
            typeof(ValuationAssessmentRead).GetProperty(nameof(ValuationAssessmentRead.Disclosure))!.PropertyType);
    }

    private static ValuationMaximumPriceInputs Example() =>
        new(
            491.7153m,
            [
                new(ValuationScenarioKind.Bear, 400m),
                new(ValuationScenarioKind.Base, 491.7153m),
                new(ValuationScenarioKind.Bull, 600m),
            ],
            0.20m,
            2,
            "9f2c4a1d5b7e8c0a3d6f9b2e5c8a1d4f7b0e3c6a9d2f5b8e1c4a7d0f3b6e9c2a",
            400m,
            new DateTime(2026, 12, 11, 0, 0, 0, DateTimeKind.Utc));
}
