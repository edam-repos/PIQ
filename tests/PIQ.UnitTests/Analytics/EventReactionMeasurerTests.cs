using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins WI-0085: an event's impact can be measured from the sessions the record already holds — the drift the baseline
/// was carrying is subtracted from the move the reaction window made, the difference is translated into points of the
/// material band, and an event whose reaction cannot be measured says why instead of reporting a zero.
/// </summary>
public sealed class EventReactionMeasurerTests
{
    private static readonly DateTime Start = new(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void WithoutAMonthOfSessions_IsNotMeasuredAndNamesTheShortfall()
    {
        // Ten sessions of baseline is a fortnight and a bit: too short for the drift to be separated from the event.
        var bars = Series(Repeat(100m, 10).Concat([100m]));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(10), bars);

        Assert.False(measurement.IsMeasured);
        Assert.Equal(0m, measurement.ConfidenceImpact);
        Assert.Equal(0m, measurement.RiskImpact);
        Assert.Equal(0m, measurement.ExpectationImpact);
        Assert.Equal(10, measurement.BaselineSessions);
        Assert.Empty(measurement.Evidence);
        Assert.Contains("20 are required", measurement.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutASessionOnOrAfterTheEvent_IsNotMeasuredBecauseTheReactionHasNotHappenedYet()
    {
        var bars = Series(Repeat(100m, 25));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(25), bars);

        Assert.False(measurement.IsMeasured);
        Assert.Equal(0, measurement.ReactionSessions);
        Assert.Contains("no session is recorded on or after", measurement.Rationale, StringComparison.Ordinal);
        Assert.Contains("2026-01-30", measurement.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void ANegativeReaction_MovesConfidenceAndExpectationsDownAndRiskUp()
    {
        // Flat baseline, then a ten percent fall from the pre-event close: minus ten percent of abnormal return at two
        // points per percent is a twenty point movement, and the magnitude the calculator derives from it is eighty.
        var bars = Series(Repeat(100m, 40).Concat([100m, 95m, 92m, 90m, 90m]));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(40), bars);

        Assert.True(measurement.IsMeasured);
        Assert.Equal(-10.00m, measurement.AbnormalReturnPercent);
        Assert.Equal(-20.00m, measurement.ConfidenceImpact);
        Assert.Equal(20.00m, measurement.RiskImpact);
        Assert.Equal(-20.00m, measurement.ExpectationImpact);
        Assert.Equal(40, measurement.BaselineSessions);
        Assert.Equal(5, measurement.ReactionSessions);
        Assert.Equal(4, measurement.Evidence.Count);
    }

    [Fact]
    public void APositiveReaction_MirrorsTheSameMovementOntoRisk()
    {
        var bars = Series(Repeat(100m, 40).Concat([100m, 105m, 108m, 110m, 110m]));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(40), bars);

        Assert.True(measurement.IsMeasured);
        Assert.Equal(10.00m, measurement.AbnormalReturnPercent);
        Assert.Equal(20.00m, measurement.ConfidenceImpact);
        Assert.Equal(-20.00m, measurement.RiskImpact);
        Assert.Equal(20.00m, measurement.ExpectationImpact);
    }

    [Fact]
    public void TheBaselineDrift_IsSubtractedFromTheRawMove()
    {
        // Twenty sessions at 100 then a single ten percent step: the baseline was already rising half a percent a
        // session, so a flat reaction window is a half percent of *abnormal* decline — one point, not zero.
        var bars = Series(Repeat(100m, 20).Concat([110m, 110m]));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(21), bars);

        Assert.True(measurement.IsMeasured);
        Assert.Equal(0m, measurement.AbnormalReturnPercent + 0.50m);
        Assert.Equal(-1.00m, measurement.ConfidenceImpact);
        Assert.Equal(1.00m, measurement.RiskImpact);
        Assert.Contains("baseline drift", string.Join(Environment.NewLine, measurement.Evidence), StringComparison.Ordinal);
    }

    [Fact]
    public void AMoveLargerThanOneBand_IsCappedAtTheBand()
    {
        // A forty percent fall is more than three bands of movement; the measurement reports one band, because beyond
        // it the composite scores are speaking, not the event.
        var bars = Series(Repeat(100m, 40).Concat([100m, 90m, 80m, 70m, 60m]));

        var measurement = EventReactionMeasurer.Measure(Start.AddDays(40), bars);

        Assert.True(measurement.IsMeasured);
        Assert.Equal(-25.00m, measurement.ConfidenceImpact);
        Assert.Equal(25.00m, measurement.RiskImpact);
        Assert.Contains("capped at one", string.Join(Environment.NewLine, measurement.Evidence), StringComparison.Ordinal);
    }

    [Fact]
    public void SessionsWithoutAUsableClose_AreIgnoredRatherThanCountedAsFlat()
    {
        var closes = Repeat(100m, 40).Concat([100m, 0m, 95m, 92m, 90m, 90m]).ToArray();
        var measurement = EventReactionMeasurer.Measure(Start.AddDays(40), Series(closes));

        // The zero-close session is dropped, so the window still reaches five usable sessions and the same exit.
        Assert.True(measurement.IsMeasured);
        Assert.Equal(5, measurement.ReactionSessions);
        Assert.Equal(-10.00m, measurement.AbnormalReturnPercent);
    }

    [Fact]
    public void TheSameSessions_HashTheSameAndDifferentClosesDoNot()
    {
        var closes = Repeat(100m, 40).Concat([100m, 95m, 92m, 90m, 90m]).ToArray();

        var first = EventReactionMeasurer.Measure(Start.AddDays(40), Series(closes));
        var second = EventReactionMeasurer.Measure(Start.AddDays(40), Series(closes));
        var moved = EventReactionMeasurer.Measure(Start.AddDays(40), Series(Repeat(100m, 40).Concat([100m, 95m, 92m, 90m, 89m])));

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
        Assert.NotEqual(first.EvidenceFingerprint, moved.EvidenceFingerprint);
        Assert.Equal(64, first.EvidenceFingerprint.Length);
    }

    private static IEnumerable<decimal> Repeat(decimal value, int count) =>
        Enumerable.Repeat(value, count);

    private static TradeBar[] Series(IEnumerable<decimal> closes) =>
        closes
            .Select((close, index) => new TradeBar
            {
                TradingDate = Start.AddDays(index),
                Open = close,
                High = close,
                Low = close,
                Close = close,
                AdjustedClose = close,
                Volume = 1_000_000,
            })
            .ToArray();
}
