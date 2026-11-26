using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0132</c> and <c>DEC-107</c>: the coefficient is the platform's Pearson correlation over daily returns on
/// the sessions two recorded series actually share, a pair with too little overlap is absent rather than zero, the
/// diagonal is not served, and the matrix is fingerprinted from the rows it read.
/// </summary>
public sealed class CorrelationMatrixCalculatorTests
{
    [Fact]
    public void IdenticalRecordedSeriesCorrelatePerfectly()
    {
        var closes = Enumerable.Range(0, 26).Select(index => 100m + (index % 5) * 3m).ToArray();

        var matrix = CorrelationMatrixCalculator.Compute(
            [Series("AAA", closes), Series("BBB", closes)]);

        var pair = Assert.Single(matrix.Pairs);
        Assert.Equal(1.0000m, pair.Coefficient);
        Assert.Equal(25, pair.SessionsUsed);
        Assert.Null(pair.Note);
        Assert.Null(matrix.Note);
        Assert.Equal(64, pair.EvidenceFingerprint.Length);
    }

    [Fact]
    public void ReturnSeriesThatMoveInOppositeDirectionsCorrelateMinusOne()
    {
        // Each session alternates +10% and -10%; the second series alternates the other way, so its return is exactly the
        // first one's negated on every aligned session.
        var first = Alternating(upFirst: true);
        var second = Alternating(upFirst: false);

        var matrix = CorrelationMatrixCalculator.Compute(
            [Series("UP", first), Series("DOWN", second)]);

        var pair = Assert.Single(matrix.Pairs);
        Assert.Equal(-1.0000m, pair.Coefficient);
        Assert.Equal(24, pair.SessionsUsed);
    }

    [Fact]
    public void APairWithTooFewSharedSessionsIsAbsentRatherThanZero()
    {
        var matrix = CorrelationMatrixCalculator.Compute(
            [Series("AAA", Alternating(upFirst: true, count: 10)), Series("BBB", Alternating(upFirst: false, count: 10))]);

        var pair = Assert.Single(matrix.Pairs);
        Assert.Null(pair.Coefficient);
        Assert.Equal(9, pair.SessionsUsed);
        Assert.Contains("at least 20", pair.Note, StringComparison.Ordinal);
        Assert.NotNull(matrix.Note);
    }

    [Fact]
    public void SeriesAreAlignedByRecordedSessionRatherThanByPosition()
    {
        // The second series misses one session the first recorded. Its return for the following date spans the gap, and
        // the pair uses only the sessions both series recorded.
        var first = Enumerable.Range(0, 30).Select(index => 100m + index).ToArray();
        var second = Enumerable.Range(0, 30).Select(index => 200m - index).ToArray();

        var matrix = CorrelationMatrixCalculator.Compute(
            [Series("AAA", first), Series("BBB", second, skipSession: 5)]);

        var pair = Assert.Single(matrix.Pairs);
        Assert.Equal(28, pair.SessionsUsed);
        Assert.NotNull(pair.Coefficient);
        Assert.NotNull(pair.FirstSession);
        Assert.NotNull(pair.LastSession);
    }

    [Fact]
    public void TheMatrixServesOffDiagonalPairsOnlyInOrdinalOrder()
    {
        var closes = Alternating(upFirst: true);

        var matrix = CorrelationMatrixCalculator.Compute(
            [
                Series("ZZZ", closes),
                Series("AAA", Alternating(upFirst: false)),
                Series("MMM", closes.Select(close => close * 2m).ToArray()),
            ]);

        Assert.Equal(new[] { "AAA", "MMM", "ZZZ" }, matrix.Members);
        Assert.Equal(3, matrix.Pairs.Count);
        Assert.DoesNotContain(matrix.Pairs, pair => pair.FirstSymbol == pair.SecondSymbol);
        Assert.Equal(("AAA", "MMM"), (matrix.Pairs[0].FirstSymbol, matrix.Pairs[0].SecondSymbol));
        Assert.Equal(("AAA", "ZZZ"), (matrix.Pairs[1].FirstSymbol, matrix.Pairs[1].SecondSymbol));
        Assert.Equal(("MMM", "ZZZ"), (matrix.Pairs[2].FirstSymbol, matrix.Pairs[2].SecondSymbol));
        Assert.Equal(20, matrix.MinimumSessions);
    }

    [Fact]
    public void ASingleRecordedSeriesProducesNoMatrixAndSaysWhy()
    {
        var matrix = CorrelationMatrixCalculator.Compute([Series("AAA", Alternating(upFirst: true))]);

        Assert.Single(matrix.Members);
        Assert.Empty(matrix.Pairs);
        Assert.NotNull(matrix.Note);
        Assert.Contains("at least 2", matrix.Note, StringComparison.Ordinal);
        Assert.Equal(64, matrix.EvidenceFingerprint.Length);
    }

    [Fact]
    public void ASeriesWithNoVariationHasNoDefinedCoefficient()
    {
        var flat = Enumerable.Repeat(100m, 26).ToArray();

        var matrix = CorrelationMatrixCalculator.Compute(
            [Series("FLAT", flat), Series("MOVE", Alternating(upFirst: true))]);

        var pair = Assert.Single(matrix.Pairs);
        Assert.Null(pair.Coefficient);
        Assert.Contains("does not vary", pair.Note, StringComparison.Ordinal);
    }

    [Fact]
    public void TheMatrixFingerprintIsStableAndChangesWithARecordedClose()
    {
        var closes = Alternating(upFirst: true);
        var first = CorrelationMatrixCalculator.Compute(
            [Series("AAA", closes), Series("BBB", Alternating(upFirst: false))]);
        var second = CorrelationMatrixCalculator.Compute(
            [Series("AAA", closes), Series("BBB", Alternating(upFirst: false))]);

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);

        var changed = (decimal[])closes.Clone();
        changed[4] += 1m;
        var third = CorrelationMatrixCalculator.Compute(
            [Series("AAA", changed), Series("BBB", Alternating(upFirst: false))]);

        Assert.NotEqual(first.EvidenceFingerprint, third.EvidenceFingerprint);
    }

    [Fact]
    public void TheCohortBoundsAreThePlatforms()
    {
        Assert.Equal(20, CorrelationMatrixCalculator.MinimumCommonReturnSessions);
        Assert.Equal(2, CorrelationMatrixCalculator.MinimumMembers);
        Assert.Equal(10, CorrelationMatrixCalculator.MaximumMembers);
    }

    /// <summary>A recorded series whose sessions start on 2025-01-01 and run daily.</summary>
    private static RecordedBarSeries Series(string symbol, decimal[] closes, int skipSession = -1)
    {
        var first = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var bars = new List<TradeBar>(closes.Length);

        for (var index = 0; index < closes.Length; index++)
        {
            if (index == skipSession)
            {
                continue;
            }

            bars.Add(new TradeBar
            {
                TradingDate = first.AddDays(index),
                Open = closes[index],
                High = closes[index],
                Low = closes[index],
                Close = closes[index],
                AdjustedClose = closes[index],
                Volume = 1_000_000,
            });
        }

        return new RecordedBarSeries(Guid.NewGuid(), symbol, bars.Count, bars);
    }

    /// <summary>
    /// A series whose consecutive returns alternate between +10% and -10%, starting in the named direction.
    /// </summary>
    private static decimal[] Alternating(bool upFirst, int count = 25)
    {
        var closes = new decimal[count];
        closes[0] = 100m;

        for (var index = 1; index < count; index++)
        {
            var up = upFirst == (index % 2 == 1);
            closes[index] = up ? closes[index - 1] * 1.1m : closes[index - 1] * 0.9m;
        }

        return closes;
    }
}
