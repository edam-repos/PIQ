using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One opportunity's recorded evidence paired with what actually happened (<c>WI-0146</c>, <c>DEC-116</c>): the seven
/// sub-scores the platform stored when it assessed the opportunity, and the forecast accuracy the record now shows.
/// </summary>
/// <remarks>
/// The pair is the loop's unit of evidence. Both halves are recorded facts: the sub-scores come from a stored assessment
/// row, the accuracy from resolved expectations. Nothing here is recomputed from the other half, so a diagnostic over
/// these pairs says something about the weights the assessment used rather than about the diagnostic itself.
/// </remarks>
/// <param name="Symbol">Ticker the pair is filed under.</param>
/// <param name="AssessedAt">Instant the assessment row that carries the sub-scores was recorded.</param>
/// <param name="Dimensions">The seven sub-scores as recorded; a dimension with no evidence carries no score.</param>
/// <param name="RealisedAccuracyPercent">How close the recorded forecasts came, from the variance analysis.</param>
public sealed record MoifOutcomePair(
    string Symbol,
    DateTime AssessedAt,
    IReadOnlyList<MoifSubScore> Dimensions,
    decimal RealisedAccuracyPercent);

/// <summary>
/// How one dimension's recorded sub-scores related to the outcomes (<c>WI-0146</c>): the number of pairs it could be
/// measured on and its coefficient against the realised accuracy.
/// </summary>
/// <param name="Dimension">Which of the seven dimensions this is.</param>
/// <param name="Pairs">Pairs where the dimension carried a score.</param>
/// <param name="Correlation">Pearson coefficient of sub-score against realised accuracy, or <c>null</c> when it is not measurable.</param>
/// <param name="Note">Why the coefficient is absent, or how to read it.</param>
public sealed record DimensionDiagnostic(
    MoifDimension Dimension,
    int Pairs,
    decimal? Correlation,
    string Note);

/// <summary>One weight the proposal would move (<c>WI-0146</c>).</summary>
/// <param name="Dimension">Dimension whose weight moves.</param>
/// <param name="FromWeight">Weight in force, as a share of the opportunity score.</param>
/// <param name="ToWeight">Weight the proposal would put in force.</param>
public sealed record MoifWeightChange(
    MoifDimension Dimension,
    decimal FromWeight,
    decimal ToWeight)
{
    /// <summary>The move in points of the 0–100 opportunity score.</summary>
    public decimal DeltaPoints => Math.Round((ToWeight - FromWeight) * 100m, 2, MidpointRounding.AwayFromZero);
}

/// <summary>
/// What the calibration loop proposes, and why (<c>WI-0146</c>, <c>DEC-115</c>, <c>DEC-116</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>It proposes; it never applies.</b> A proposal names the version it was computed from and the version it would
/// create, lists every weight it would move, and carries the diagnostics behind the move. Recording it is a new fact; a
/// weight in force changes only when a person reviews the proposal and a new version of the contract is shipped
/// (<c>DEC-115</c>). <c>AGENTS.md</c> §4 forbids an agent overriding quantitative MOIF scores, and a loop that did it from a
/// scheduler would be the same act with a longer delay.
/// </para>
/// <para>
/// <b>It refuses when the record cannot distinguish the dimensions.</b> A spread of coefficients below
/// <see cref="MoifCalibrationCalculator.MinimumCorrelationSpread"/> over the minimum number of pairs means the outcomes do
/// not separate the dimensions, so moving a weight would be decoration, not calibration. The refusal is a result and is
/// recorded with its counts.
/// </para>
/// </remarks>
/// <param name="IsProposed">Whether the record supported a proposal.</param>
/// <param name="Reason">Why no proposal was made, or <c>null</c> when one was.</param>
/// <param name="FromVersion">Weight version the diagnostics were read against.</param>
/// <param name="ProposedVersion">Version the proposal would create when applied.</param>
/// <param name="Proposed">The weight set the proposal would put in force, or <c>null</c>.</param>
/// <param name="Changes">The weights the proposal moves, in dimension order.</param>
/// <param name="Diagnostics">Every dimension's diagnostic, including the ones that could not be measured.</param>
/// <param name="PairCount">Recorded outcome pairs the analysis read.</param>
/// <param name="MinimumPairs">Pairs the loop needs before it will propose anything.</param>
/// <param name="Rationale">The sentence a person reads, with the counts and the move in it.</param>
/// <param name="EvidenceFingerprint">Digest of the pairs, the diagnostics and the proposed weights; never of the clock.</param>
public sealed record MoifWeightProposal(
    bool IsProposed,
    string? Reason,
    string FromVersion,
    string ProposedVersion,
    MoifWeightSet? Proposed,
    IReadOnlyList<MoifWeightChange> Changes,
    IReadOnlyList<DimensionDiagnostic> Diagnostics,
    int PairCount,
    int MinimumPairs,
    string Rationale,
    string EvidenceFingerprint);

/// <summary>
/// The calibration loop's arithmetic (<c>WI-0146</c>, <c>DEC-116</c>): a bounded, reviewed move of MOIF weight from the
/// dimension the record separates least to the dimension it separates most.
/// </summary>
/// <remarks>
/// <b>The rule is small on purpose.</b> It moves at most <see cref="StepWeight"/> from one dimension to another, never
/// takes a weight outside <see cref="MoifWeightSet.MinimumDimensionWeight"/>…<see cref="MoifWeightSet.MaximumDimensionWeight"/>,
/// leaves the five other dimensions untouched and preserves the sum. A larger step, or a re-fit of every weight, would
/// make one small sample rewrite the scoring contract; a bounded step makes the proposal reviewable, reversible and
/// obviously derived from the counts beside it.
/// </remarks>
public static class MoifCalibrationCalculator
{
    /// <summary>Recorded outcome pairs the loop needs before it proposes anything.</summary>
    public const int MinimumPairs = 8;

    /// <summary>Spread of the dimension coefficients below which the record does not separate the dimensions.</summary>
    public const decimal MinimumCorrelationSpread = 0.15m;

    /// <summary>Weight the proposal may move, as a share of the opportunity score.</summary>
    public const decimal StepWeight = 0.02m;

    /// <summary>Computes a proposal, or the reason the record cannot support one.</summary>
    /// <param name="pairs">Recorded evidence-and-outcome pairs.</param>
    /// <param name="baseline">Weight set in force; the platform's baseline when omitted.</param>
    /// <returns>The proposal, or the refusal with its counts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pairs"/> is null.</exception>
    public static MoifWeightProposal Propose(
        IReadOnlyList<MoifOutcomePair> pairs,
        MoifWeightSet? baseline = null)
    {
        ArgumentNullException.ThrowIfNull(pairs);

        var weights = baseline ?? MoifWeightSet.Baseline;
        var diagnostics = Diagnose(pairs);

        if (pairs.Count < MinimumPairs)
        {
            return Refuse(
                pairs,
                diagnostics,
                weights,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The record holds {pairs.Count} outcome pair(s); a weight proposal needs at least {MinimumPairs}, because a coefficient over fewer rows describes the sample rather than the scoring."));
        }

        var measured = diagnostics.Where(diagnostic => diagnostic.Correlation is not null).ToArray();

        if (measured.Length < 2)
        {
            return Refuse(
                pairs,
                diagnostics,
                weights,
                "Fewer than two dimensions carry a measurable coefficient, so the record cannot say which weight should move.");
        }

        var best = measured.MaxBy(diagnostic => diagnostic.Correlation!.Value)!;
        var worst = measured.MinBy(diagnostic => diagnostic.Correlation!.Value)!;
        var spread = Math.Round(best.Correlation!.Value - worst.Correlation!.Value, 4, MidpointRounding.AwayFromZero);

        if (spread < MinimumCorrelationSpread)
        {
            return Refuse(
                pairs,
                diagnostics,
                weights,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The record does not separate the dimensions: the coefficients span {spread:0.####}, below the {MinimumCorrelationSpread:0.####} a proposal needs, so moving a weight would be decoration rather than calibration."));
        }

        var current = weights.All.ToArray();
        var bestIndex = (int)best.Dimension;
        var worstIndex = (int)worst.Dimension;

        var moved = current
            .Select((weight, index) => index switch
            {
                _ when index == bestIndex => Math.Min(MoifWeightSet.MaximumDimensionWeight, weight + StepWeight),
                _ when index == worstIndex => Math.Max(MoifWeightSet.MinimumDimensionWeight, weight - StepWeight),
                _ => weight,
            })
            .ToArray();

        if (moved[bestIndex] == current[bestIndex] && moved[worstIndex] == current[worstIndex])
        {
            return Refuse(
                pairs,
                diagnostics,
                weights,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The dimensions the record separates most and least ({best.Dimension} and {worst.Dimension}) already sit against the weight band, so there is nowhere for a bounded step to go."));
        }

        // A step that hits a band on one side only leaves the sum short or long by the part it lost; the residual goes to
        // the dimension that still has headroom, so the set continues to sum to one.
        var residual = 1m - moved.Sum();
        if (residual != 0m)
        {
            var headroomIndex = moved[bestIndex] > current[bestIndex] && moved[bestIndex] + residual <= MoifWeightSet.MaximumDimensionWeight
                ? bestIndex
                : worstIndex;
            moved[headroomIndex] += residual;
        }

        if (moved.SequenceEqual(current))
        {
            return Refuse(
                pairs,
                diagnostics,
                weights,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The weight band leaves no room for the move: {best.Dimension} cannot take a step and {worst.Dimension} cannot give one without leaving the {MoifWeightSet.MinimumDimensionWeight:0.00}…{MoifWeightSet.MaximumDimensionWeight:0.00} band."));
        }

        var rounded = moved
            .Select(weight => Math.Round(weight, 4, MidpointRounding.AwayFromZero))
            .ToArray();

        var drift = 1m - rounded.Sum();
        if (drift != 0m)
        {
            var adjust = rounded[bestIndex] + drift <= MoifWeightSet.MaximumDimensionWeight ? bestIndex : worstIndex;
            rounded[adjust] = Math.Round(rounded[adjust] + drift, 4, MidpointRounding.AwayFromZero);
        }

        var proposed = MoifWeightSet.Create(
            MoifWeightSet.NextVersion(weights.Version),
            string.Create(CultureInfo.InvariantCulture, $"Calibration proposal over {pairs.Count} recorded outcome pair(s)"),
            rounded);

        var changes = Enum.GetValues<MoifDimension>()
            .Where(dimension => current[(int)dimension] != proposed.All[(int)dimension])
            .Select(dimension => new MoifWeightChange(
                dimension,
                current[(int)dimension],
                proposed.All[(int)dimension]))
            .ToArray();

        var rationale = string.Create(
            CultureInfo.InvariantCulture,
            $"Over {pairs.Count} recorded outcome pair(s), {best.Dimension} carried the strongest association with the realised accuracy (r = {Format(best.Correlation!.Value)}, {best.Pairs} pair(s)) and {worst.Dimension} the weakest (r = {Format(worst.Correlation!.Value)}, {worst.Pairs} pair(s)). The proposal moves {changes.Length} weight(s), each by at most {(StepWeight * 100m):0.##} points, and creates {proposed.Version}. It is recorded, not applied: the weights in force change only by a reviewed contract, and the read that used them names the version (DEC-115).");

        return new MoifWeightProposal(
            IsProposed: true,
            Reason: null,
            FromVersion: weights.Version,
            ProposedVersion: proposed.Version,
            Proposed: proposed,
            Changes: changes,
            Diagnostics: diagnostics,
            PairCount: pairs.Count,
            MinimumPairs: MinimumPairs,
            Rationale: rationale,
            EvidenceFingerprint: Fingerprint(pairs, diagnostics, proposed));
    }

    private static IReadOnlyList<DimensionDiagnostic> Diagnose(IReadOnlyList<MoifOutcomePair> pairs)
    {
        var diagnostics = new List<DimensionDiagnostic>(7);

        foreach (var dimension in Enum.GetValues<MoifDimension>())
        {
            var measured = pairs
                .Select(pair => (SubScore: pair.Dimensions.FirstOrDefault(score => score.Dimension == dimension && score.IsAvailable), pair.RealisedAccuracyPercent))
                .Where(pair => pair.SubScore is not null)
                .Select(pair => (Score: pair.SubScore!.Score, pair.RealisedAccuracyPercent))
                .ToArray();

            if (measured.Length < 3)
            {
                diagnostics.Add(new DimensionDiagnostic(
                    dimension,
                    measured.Length,
                    null,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{measured.Length} pair(s) carry this dimension's score; three are needed before a coefficient means anything.")));
                continue;
            }

            var coefficient = Correlation(
                measured.Select(pair => pair.Score).ToArray(),
                measured.Select(pair => pair.RealisedAccuracyPercent).ToArray());

            diagnostics.Add(new DimensionDiagnostic(
                dimension,
                measured.Length,
                coefficient is null ? null : Math.Round(coefficient.Value, 4, MidpointRounding.AwayFromZero),
                coefficient is null
                    ? "The recorded scores do not vary across the pairs, so no coefficient exists."
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"Association over {measured.Length} recorded pair(s); a coefficient is a description of this sample, not a cause.")));
        }

        return diagnostics;
    }

    private static decimal? Correlation(IReadOnlyList<decimal> scores, IReadOnlyList<decimal> outcomes)
    {
        var meanScore = scores.Average();
        var meanOutcome = outcomes.Average();

        var covariance = 0m;
        var scoreVariance = 0m;
        var outcomeVariance = 0m;

        for (var index = 0; index < scores.Count; index++)
        {
            var scoreDeviation = scores[index] - meanScore;
            var outcomeDeviation = outcomes[index] - meanOutcome;

            covariance += scoreDeviation * outcomeDeviation;
            scoreVariance += scoreDeviation * scoreDeviation;
            outcomeVariance += outcomeDeviation * outcomeDeviation;
        }

        if (scoreVariance <= 0m || outcomeVariance <= 0m)
        {
            return null;
        }

        return (decimal)Math.Clamp(
            (double)(covariance / (decimal)Math.Sqrt((double)(scoreVariance * outcomeVariance))),
            -1d,
            1d);
    }

    private static MoifWeightProposal Refuse(
        IReadOnlyList<MoifOutcomePair> pairs,
        IReadOnlyList<DimensionDiagnostic> diagnostics,
        MoifWeightSet weights,
        string reason) =>
        new(
            IsProposed: false,
            Reason: reason,
            FromVersion: weights.Version,
            ProposedVersion: MoifWeightSet.NextVersion(weights.Version),
            Proposed: null,
            Changes: [],
            Diagnostics: diagnostics,
            PairCount: pairs.Count,
            MinimumPairs: MinimumPairs,
            Rationale: string.Create(CultureInfo.InvariantCulture, $"No weight is proposed: {reason} The weights in force stay {weights.Version}."),
            EvidenceFingerprint: Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(
                CultureInfo.InvariantCulture,
                $"refused|{weights.Version}|{pairs.Count}|{reason}")))));

    private static string Fingerprint(
        IReadOnlyList<MoifOutcomePair> pairs,
        IReadOnlyList<DimensionDiagnostic> diagnostics,
        MoifWeightSet proposed)
    {
        var builder = new StringBuilder();

        foreach (var pair in pairs.OrderBy(pair => pair.Symbol, StringComparer.Ordinal).ThenBy(pair => pair.AssessedAt))
        {
            builder.Append(CultureInfo.InvariantCulture, $"pair|{pair.Symbol}|{pair.AssessedAt:O}|{pair.RealisedAccuracyPercent:0.####}|");

            foreach (var score in pair.Dimensions.OrderBy(score => score.Dimension))
            {
                builder.Append(CultureInfo.InvariantCulture, $"{score.Dimension}={(score.IsAvailable ? score.Score.ToString("0.####", CultureInfo.InvariantCulture) : "n/a")}|");
            }
        }

        foreach (var diagnostic in diagnostics)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"diag|{diagnostic.Dimension}|{diagnostic.Pairs}|{(diagnostic.Correlation is null ? "n/a" : diagnostic.Correlation.Value.ToString("0.######", CultureInfo.InvariantCulture))}|");
        }

        builder.Append(proposed.Fingerprint);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static string Format(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
