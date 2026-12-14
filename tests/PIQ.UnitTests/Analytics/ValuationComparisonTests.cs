using System.Reflection;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.8</c> (<c>WI-0254</c>, PIQ 09 §5.6): the comparison of two recorded assessments — the methods whose values
/// moved with their old and new numbers, the authored parameters that differ between two set versions, the price move that
/// changed no method, and the explicit *nothing changed*.
/// </summary>
/// <remarks>
/// Every number is checkable by hand: a discounted cash flow reading of <b>316.5382</b> that becomes <b>320.0000</b> moved by
/// <b>3.4618</b>; a close of <b>395</b> that becomes <b>400</b> moved <b>5</b>, which is <b>1.2658%</b> up.
/// </remarks>
public sealed class ValuationComparisonTests
{
    [Fact]
    public void NothingChangedIsAnAnswerAndNotAnEmptyList()
    {
        var comparison = ValuationComparisonCalculator.Compare(Row(), Row(calculatedAt: Later()), Set(), Set());

        Assert.True(comparison.IsComparable);
        Assert.True(comparison.NothingChanged);
        Assert.Equal(ValuationComparisonCalculator.NothingChangedStatement, comparison.Summary);
        Assert.Empty(comparison.MovedMethods);
        Assert.Equal(3, comparison.UnchangedMethods.Count);
        Assert.True(comparison.SetChange!.SameParameters);
        Assert.False(comparison.PriceMove.Moved);
    }

    [Fact]
    public void AMovedMethodIsNamedWithItsOldAndNewValue()
    {
        var comparison = ValuationComparisonCalculator.Compare(
            Row(),
            Row(cashFlow: 320.0000m, fingerprint: "f2", calculatedAt: Later()),
            Set(),
            Set());

        Assert.False(comparison.NothingChanged);

        var moved = Assert.Single(comparison.MovedMethods);
        Assert.Equal("Base", moved.Scenario);
        Assert.Equal(ValuationMethods.DiscountedCashFlow, moved.Method);
        Assert.Equal(316.5382m, moved.From);
        Assert.Equal(320.0000m, moved.To);
        Assert.Equal(3.4618m, moved.Delta);

        // The peer multiple did not move, and it is reported as an unchanged reading rather than dropped.
        Assert.Contains(comparison.UnchangedMethods, method => method.Method == ValuationMethods.PeerMultiples);
        Assert.Contains("1 method value(s) moved", comparison.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePriceMoveThatMovedNothingIsNamedAsSuch()
    {
        var comparison = ValuationComparisonCalculator.Compare(
            Row(close: 395m),
            Row(close: 400m, calculatedAt: Later()),
            Set(),
            Set());

        // The fingerprint covers the aggregates and the cohort, not the close, so the inputs are identical and only the price moved.
        Assert.False(comparison.NothingChanged);
        Assert.Empty(comparison.MovedMethods);
        Assert.True(comparison.PriceMove.Moved);
        Assert.Equal(5m, comparison.PriceMove.Amount);
        Assert.Equal(1.2658m, comparison.PriceMove.Percent);
        Assert.Equal(ValuationComparisonCalculator.DirectionUp, comparison.PriceMove.Direction);
        Assert.Contains("no method's value changed", comparison.PriceMove.Statement, StringComparison.Ordinal);
        Assert.Contains("not a reason to reassess", comparison.PriceMove.Statement, StringComparison.Ordinal);
    }

    [Fact]
    public void ACloseThatDidNotMoveSaysSo()
    {
        var comparison = ValuationComparisonCalculator.Compare(Row(), Row(calculatedAt: Later()), Set(), Set());

        Assert.False(comparison.PriceMove.Moved);
        Assert.Equal(ValuationComparisonCalculator.DirectionLevel, comparison.PriceMove.Direction);
        Assert.Contains("did not move", comparison.PriceMove.Statement, StringComparison.Ordinal);
    }

    [Fact]
    public void ANewAssumptionVersionIsListedParameterByParameter()
    {
        var comparison = ValuationComparisonCalculator.Compare(
            Row(setVersion: 1, fingerprint: "a"),
            Row(setVersion: 2, fingerprint: "b", calculatedAt: Later()),
            Set(margin: 0.15m, baseDiscount: 0.10m),
            Set(margin: 0.20m, baseDiscount: 0.11m, fingerprint: "f2", version: 2));

        Assert.False(comparison.NothingChanged);

        var setChange = comparison.SetChange!;
        Assert.False(setChange.SameParameters);
        Assert.Equal(1, setChange.FromVersion);
        Assert.Equal(2, setChange.ToVersion);
        Assert.Contains(setChange.Changes, change =>
            change.Parameter == "marginOfSafety" && change.From == "0.15" && change.To == "0.2");
        Assert.Contains(setChange.Changes, change =>
            change.Parameter == "scenarios[Base].discountRate" && change.From == "0.1" && change.To == "0.11");
        Assert.Contains("2 parameter(s) differ", comparison.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void AVersionThatRepeatsTheSameNumbersChangesNoParameter()
    {
        var comparison = ValuationComparisonCalculator.Compare(
            Row(setVersion: 1),
            Row(setVersion: 2, calculatedAt: Later()),
            Set(margin: 0.2m),
            Set(margin: 0.2m));

        Assert.True(comparison.SetChange!.SameParameters);
        Assert.Empty(comparison.SetChange.Changes);
    }

    [Fact]
    public void AnAbsentCloseIsAnAbsenceAndNotAZero()
    {
        var comparison = ValuationComparisonCalculator.Compare(
            Row(close: null),
            Row(close: 400m, calculatedAt: Later()),
            Set(),
            Set());

        Assert.False(comparison.PriceMove.Moved);
        Assert.Null(comparison.PriceMove.Amount);
        Assert.Null(comparison.PriceMove.Percent);
        Assert.Contains("absent rather than zero", comparison.PriceMove.Statement, StringComparison.Ordinal);
    }

    [Fact]
    public void AComparisonNeedsTwoRecordedRows()
    {
        var comparison = ValuationComparisonCalculator.Absent("Only one assessment is recorded for this opportunity.");

        Assert.False(comparison.IsComparable);
        Assert.False(comparison.NothingChanged);
        Assert.Empty(comparison.MovedMethods);
        Assert.Contains("Only one assessment", comparison.Absence!, StringComparison.Ordinal);
        Assert.Contains("not an alert", comparison.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void TheExternalFigureCannotEnterTheComposite()
    {
        // WAVE-4.8 (WI-0255): the provider's target is not in the input record the methods read, so no method can reach it. The
        // reflection is the proof, not a promise: the composite's inputs are ValuationAggregates and ValuationMethodInputs.
        foreach (var type in new[] { typeof(ValuationAggregates), typeof(ValuationMethodInputs) })
        {
            Assert.DoesNotContain(
                type.GetProperties(BindingFlags.Public | BindingFlags.Instance),
                property => property.Name.Contains("Target", StringComparison.OrdinalIgnoreCase));
        }
    }

    private static DateTimeOffset Later() => new(2026, 12, 14, 11, 18, 35, TimeSpan.Zero);

    private static ValuationAssessmentSnapshot Row(
        decimal cashFlow = 316.5382m,
        decimal? close = 400m,
        DateTimeOffset? calculatedAt = null,
        int setVersion = 1,
        string fingerprint = "f1") =>
        new(
            Guid.NewGuid(),
            calculatedAt ?? new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero),
            setVersion,
            fingerprint,
            495.8577m,
            491.7153m,
            400m,
            600m,
            close,
            new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            [
                new("Base", ValuationMethods.PeerMultiples, "P/E (trailing twelve months)", 900m, 0.4m),
                new("Base", ValuationMethods.DiscountedCashFlow, "Discounted cash flow", cashFlow, 0.4m),
                new("Base", ValuationMethods.DividendDiscount, "Dividend discount", 25.5m, 0.2m),
            ]);

    private static ValuationSetSnapshot Set(
        decimal margin = 0.2m,
        decimal baseDiscount = 0.10m,
        string fingerprint = "f1",
        int version = 1) =>
        new(
            version,
            fingerprint,
            3,
            0.025m,
            margin,
            0m,
            0m,
            0.4m,
            0.4m,
            0.2m,
            [
                new("Bear", 0.25m, 0.02m, 0.09m, 18m, 0.01m),
                new("Base", 0.50m, 0.08m, baseDiscount, 22.5m, 0.03m),
                new("Bull", 0.25m, 0.15m, 0.11m, 27m, 0.05m),
            ]);
}
