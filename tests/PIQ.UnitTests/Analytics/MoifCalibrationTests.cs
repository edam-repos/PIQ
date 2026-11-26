using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WI-0145</c> … <c>WI-0147</c> and <c>DEC-115</c>/<c>DEC-116</c>: the MOIF weights are a named, fingerprinted contract
/// the read reports, a calibration proposal moves at most two points from the dimension the record separates least to the
/// one it separates most, every weight stays inside its band and the seven still sum to one, and a record that cannot
/// support a proposal refuses with its counts.
/// </summary>
public sealed class MoifCalibrationTests
{
    [Fact]
    public void TheBaselineWeightSetIsNamedHashesStablyAndSumsToOne()
    {
        var baseline = MoifWeightSet.Baseline;

        Assert.Equal("MOIF-W1", baseline.Version);
        Assert.Equal(1m, baseline.TotalWeight);
        Assert.Equal(baseline.Fingerprint, MoifWeightSet.Baseline.Fingerprint);
        Assert.Equal(64, baseline.Fingerprint.Length);
        Assert.Equal(baseline.MarketStructureWeight, baseline.WeightOf(MoifDimension.MarketStructure));
        Assert.Equal("MOIF-W2", MoifWeightSet.NextVersion(baseline.Version));
    }

    [Fact]
    public void AWeightSetThatDoesNotSumToOneOrLeavesTheBandIsRefused()
    {
        Assert.Throws<ArgumentException>(() => MoifWeightSet.Create("MOIF-W9", "bad", [0.10m, 0.10m, 0.10m, 0.10m, 0.10m, 0.10m, 0.10m]));
        Assert.Throws<ArgumentException>(() => MoifWeightSet.Create("MOIF-W9", "bad", [0.50m, 0.05m, 0.05m, 0.05m, 0.05m, 0.05m, 0.25m]));
        Assert.Throws<ArgumentException>(() => MoifWeightSet.Create("MOIF-W9", "bad", [0.10m, 0.10m]));
    }

    [Fact]
    public void TheCompositeSaysWhichWeightVersionItUsedAndMovesWhenTheContractMoves()
    {
        var context = new MoifScoringContext
        {
            AsOf = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
            Bars = RecordedBars(),
        };

        var baseline = MoifCompositeCalculator.Compute(context);
        var reweighted = MoifCompositeCalculator.Compute(
            context,
            MoifWeightSet.Create("MOIF-W7", "test contract", [0.30m, 0.05m, 0.30m, 0.05m, 0.05m, 0.20m, 0.05m]));

        Assert.Equal("MOIF-W1", baseline.WeightVersion);
        Assert.Equal("MOIF-W7", reweighted.WeightVersion);
        Assert.NotEqual(baseline.WeightFingerprint, reweighted.WeightFingerprint);
        Assert.Contains("Weights MOIF-W7", reweighted.Rationale, StringComparison.Ordinal);
        Assert.Equal(1m, MoifWeightSet.Baseline.TotalWeight);

        // The contract digest moves with the weights; the evidence digest does not, because the evidence is the same
        // recorded rows either way.
        Assert.Equal(baseline.EvidenceFingerprint, reweighted.EvidenceFingerprint);
    }

    [Fact]
    public void AProposalMovesTwoPointsFromTheWeakestDimensionToTheStrongestAndKeepsTheContractWhole()
    {
        var proposal = MoifCalibrationCalculator.Propose(Pairs(8));

        Assert.True(proposal.IsProposed);
        Assert.Null(proposal.Reason);
        Assert.Equal("MOIF-W1", proposal.FromVersion);
        Assert.Equal("MOIF-W2", proposal.ProposedVersion);
        Assert.Equal(8, proposal.PairCount);
        Assert.Equal(2, proposal.Changes.Count);

        var marketStructure = proposal.Changes.Single(change => change.Dimension == MoifDimension.MarketStructure);
        var securityStrength = proposal.Changes.Single(change => change.Dimension == MoifDimension.SecurityStrength);

        Assert.Equal(2m, marketStructure.DeltaPoints);
        Assert.Equal(-2m, securityStrength.DeltaPoints);

        var proposed = Assert.IsType<MoifWeightSet>(proposal.Proposed);
        Assert.Equal(0.12m, proposed.MarketStructureWeight);
        Assert.Equal(0.23m, proposed.SecurityStrengthWeight);
        Assert.Equal(1m, proposed.TotalWeight);

        // The five dimensions the record could not separate keep the weight they had.
        Assert.Equal(0.15m, proposed.TechnicalConfirmationWeight);
        Assert.Equal(0.10m, proposed.ContractQualityWeight);

        var diagnostics = proposal.Diagnostics;
        Assert.Equal(7, diagnostics.Count);
        Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Correlation is not null));
        Assert.Equal(5, diagnostics.Count(diagnostic => diagnostic.Correlation is null));
        Assert.Equal(64, proposal.EvidenceFingerprint.Length);
        Assert.Contains("recorded, not applied", proposal.Rationale, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordWithFewerPairsThanTheFloorRefusesWithItsCount()
    {
        var proposal = MoifCalibrationCalculator.Propose(Pairs(7));

        Assert.False(proposal.IsProposed);
        Assert.Null(proposal.Proposed);
        Assert.Empty(proposal.Changes);
        Assert.NotNull(proposal.Reason);
        Assert.Contains("holds 7 outcome pair(s)", proposal.Reason, StringComparison.Ordinal);
        Assert.Contains("at least 8", proposal.Reason, StringComparison.Ordinal);
        Assert.Equal("MOIF-W1", proposal.FromVersion);
    }

    [Fact]
    public void ARecordThatDoesNotSeparateTheDimensionsRefusesRatherThanMovesADecoration()
    {
        // Eight pairs whose sub-scores do not vary with the outcome: every coefficient is undefined, so no dimension can
        // be called the strongest or the weakest.
        var pairs = Enumerable.Range(0, 8)
            .Select(index => Pair(50m, 50m, 50m + index, index))
            .ToArray();

        var proposal = MoifCalibrationCalculator.Propose(pairs);

        Assert.False(proposal.IsProposed);
        Assert.Null(proposal.Proposed);
        Assert.Contains("cannot say which weight should move", proposal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AWeightAlreadyAgainstTheBandIsRefusedRatherThanForced()
    {
        // The weakest dimension already sits on the floor, so the step it would give does not exist and the set cannot
        // move without leaving the band.
        var baseline = MoifWeightSet.Create("MOIF-W3", "band test", [0.05m, 0.25m, 0.20m, 0.10m, 0.15m, 0.10m, 0.15m]);

        var proposal = MoifCalibrationCalculator.Propose(InversePairs(8), baseline);

        Assert.False(proposal.IsProposed);
        Assert.Null(proposal.Proposed);
        Assert.Contains("band", proposal.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSamePairsReproduceTheSameProposalAndFingerprint()
    {
        var first = MoifCalibrationCalculator.Propose(Pairs(9));
        var second = MoifCalibrationCalculator.Propose(Pairs(9));

        Assert.Equal(first.EvidenceFingerprint, second.EvidenceFingerprint);
        Assert.Equal(first.Proposed!.Fingerprint, second.Proposed!.Fingerprint);
        Assert.Equal(first.Proposed!.All, second.Proposed!.All);
    }

    /// <summary>Pairs where the market-structure score rises and the security-strength score falls with the outcome.</summary>
    private static MoifOutcomePair[] Pairs(int count) =>
        Enumerable.Range(0, count)
            .Select(index => Pair(index * 70m / Math.Max(1, count - 1), 70m - (index * 70m / Math.Max(1, count - 1)), index * 10m, index))
            .ToArray();

    /// <summary>Pairs where the dimension on the floor is the one the record separates least.</summary>
    private static MoifOutcomePair[] InversePairs(int count) =>
        Enumerable.Range(0, count)
            .Select(index => Pair(70m - (index * 10m), index * 10m, index * 10m, index))
            .ToArray();

    private static MoifOutcomePair Pair(decimal market, decimal security, decimal accuracy, int index) =>
        new(
            $"PAIR{index}",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index),
            [
                Score(MoifDimension.MarketStructure, market),
                Score(MoifDimension.SecurityStrength, security),
                Score(MoifDimension.TechnicalConfirmation, 50m),
                Score(MoifDimension.ContractQuality, 50m),
                Score(MoifDimension.RiskReward, 50m),
                Score(MoifDimension.HistoricalAnalogue, 50m),
                Score(MoifDimension.ThesisIntegrity, 50m),
            ],
            accuracy);

    private static MoifSubScore Score(MoifDimension dimension, decimal score) =>
        new(dimension, IsAvailable: true, score, "recorded", []);

    private static IReadOnlyList<TradeBar> RecordedBars()
    {
        var first = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return Enumerable.Range(0, 40)
            .Select(index => new TradeBar
            {
                TradingDate = first.AddDays(index),
                Open = 100m + index,
                High = 101m + index,
                Low = 99m + index,
                Close = 100m + index * 1.5m,
                AdjustedClose = 100m + index * 1.5m,
                Volume = 2_000_000,
            })
            .ToArray();
    }
}
