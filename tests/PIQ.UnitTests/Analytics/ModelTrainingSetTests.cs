using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0140</c> and <c>DEC-113</c>: a training row is a window of recorded sessions with the outcome the record
/// already holds after it, a member whose history is too short contributes a named absence rather than a row, and the
/// coverage says what the platform actually held.
/// </summary>
public sealed class ModelTrainingSetTests
{
    [Fact]
    public void AMemberWhoseRecordIsShorterThanAWindowAndAnOutcomeContributesAnAbsenceNotARow()
    {
        var set = ModelTrainingSetBuilder.Build([Series("SHORT", 100m, 101m, 102m)], 5, 3);

        Assert.Empty(set.Observations);
        Assert.Equal(0, set.Coverage.Observations);
        Assert.Equal(1, set.Coverage.Members);
        Assert.Equal(0, set.Coverage.MembersWithWindows);

        var absence = Assert.Single(set.Coverage.Absences);
        Assert.Contains("SHORT holds 3 recorded session(s)", absence, StringComparison.Ordinal);
        Assert.Contains("needs 9", absence, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryRowReservesItsOwnWindowAndTheOutcomeTheRecordHoldsAfterIt()
    {
        // 20 sessions with a 5-session window and a 3-session outcome leave starts 0…11: twelve rows.
        var series = Series("ROWS", Enumerable.Range(0, 20).Select(index => 100m + index).ToArray());
        var set = ModelTrainingSetBuilder.Build([series], 5, 3);

        Assert.Equal(12, set.Observations.Count);
        Assert.Equal(series.Bars[0].TradingDate, set.Coverage.FirstWindowStart);
        Assert.Equal(series.Bars[15].TradingDate, set.Coverage.LastWindowEnd);

        foreach (var row in set.Observations)
        {
            // The forward period starts the session after the window and ends three sessions later.
            Assert.True(row.TargetStart > row.WindowEnd);
            Assert.Equal(3, (row.TargetEnd - row.TargetStart).Days + 1);
        }
    }

    [Fact]
    public void TheFeaturesAreTheWindowsOwnVolatilityDrawdownAndMomentum()
    {
        var rising = ModelTrainingSetBuilder.Build(
            [Series("RISE", Enumerable.Range(0, 20).Select(index => 100m + (index * 2m) + (index % 3)).ToArray())],
            5,
            3);

        var row = rising.Observations[0];

        // A monotone rise never draws down from its own peak, moves forward and has dispersion in its returns.
        Assert.Equal(0m, row.TrailingDrawdownPercent);
        Assert.True(row.TrailingMomentumPercent > 0m);
        Assert.True(row.TrailingVolatilityPercent > 0m);

        var flat = ModelTrainingSetBuilder.Build([Series("FLAT", Enumerable.Repeat(100m, 20).ToArray())], 5, 3);
        Assert.Equal(0m, flat.Observations[0].TrailingMomentumPercent);
        Assert.Equal(0m, flat.Observations[0].TrailingVolatilityPercent);
        Assert.Equal(0m, flat.Observations[0].TrailingDrawdownPercent);
    }

    [Fact]
    public void TheProjectionIsTheMostRecentWindowAndCarriesNoOutcome()
    {
        var series = Series("PROJECT", Enumerable.Range(0, 20).Select(index => 100m + index).ToArray());

        var window = ModelTrainingSetBuilder.Project(series, 5);

        Assert.NotNull(window);
        Assert.Equal(series.Bars[15].TradingDate, window!.WindowStart);
        Assert.Equal(series.Bars[19].TradingDate, window.WindowEnd);
        Assert.Equal(3, window.Features.Count);
        Assert.True(window.Features[2] > 0m);
    }

    [Fact]
    public void AWindowOutsideTheDocumentedBandIsRefusedWithItsReason()
    {
        Assert.NotNull(ModelTrainingSetBuilder.Validate(4, 10));
        Assert.NotNull(ModelTrainingSetBuilder.Validate(121, 10));
        Assert.NotNull(ModelTrainingSetBuilder.Validate(20, 1));
        Assert.NotNull(ModelTrainingSetBuilder.Validate(20, 61));
        Assert.Null(ModelTrainingSetBuilder.Validate(20, 10));
        Assert.Null(ModelTrainingSetBuilder.Validate(5, 2));
    }

    private static RecordedBarSeries Series(string symbol, params decimal[] closes)
    {
        var bars = new TradeBar[closes.Length];
        var first = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        for (var index = 0; index < closes.Length; index++)
        {
            bars[index] = new TradeBar
            {
                TradingDate = first.AddDays(index),
                Open = closes[index],
                High = closes[index],
                Low = closes[index],
                Close = closes[index],
                AdjustedClose = closes[index],
                Volume = 1_000_000,
            };
        }

        return new RecordedBarSeries(Guid.NewGuid(), symbol, closes.Length, bars);
    }
}
