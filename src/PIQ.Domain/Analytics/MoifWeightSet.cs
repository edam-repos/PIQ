using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One versioned set of the seven MOIF dimension weights (<c>WI-0145</c>, <c>DEC-115</c>): the scoring contract every
/// opportunity score is a weighted mean of.
/// </summary>
/// <remarks>
/// <para>
/// <b>The weights are a contract, not a setting.</b> Until <c>WAVE-3.2</c> they lived only as seven constants inside
/// <see cref="MoifCompositeCalculator"/>, which made "what does an opportunity score of 62 mean?" a question about the
/// build that produced it rather than about the platform. A weight set is now a named, fingerprinted value: the read
/// that used it names <see cref="Version"/>, so a score recorded in March and a score recorded in June can be compared
/// only after checking that they were weighted alike.
/// </para>
/// <para>
/// <b>Versions are kept, never rewritten.</b> <see cref="Baseline"/> is the version the platform ships and the only one
/// applied by the platform itself; a calibration proposal names the version it would create and is recorded, not
/// applied (<c>DEC-115</c>). Keeping the old set reproducible is what makes a weight change reversible: reverting is
/// naming the earlier version again, not remembering what it was.
/// </para>
/// </remarks>
public sealed record MoifWeightSet
{
    /// <summary>Tolerance inside which a set of weights counts as summing to one.</summary>
    public const decimal SumTolerance = 0.0001m;

    /// <summary>Smallest weight a dimension may carry, as a share of the opportunity score.</summary>
    public const decimal MinimumDimensionWeight = 0.05m;

    /// <summary>Largest weight a dimension may carry, as a share of the opportunity score.</summary>
    public const decimal MaximumDimensionWeight = 0.30m;

    /// <summary>Identifier of the weight set, such as <c>MOIF-W1</c>.</summary>
    public required string Version { get; init; }

    /// <summary>How the set describes itself in a read.</summary>
    public required string Label { get; init; }

    /// <summary>Weight of the market-structure dimension.</summary>
    public required decimal MarketStructureWeight { get; init; }

    /// <summary>Weight of the security-strength dimension.</summary>
    public required decimal SecurityStrengthWeight { get; init; }

    /// <summary>Weight of the technical-confirmation dimension.</summary>
    public required decimal TechnicalConfirmationWeight { get; init; }

    /// <summary>Weight of the contract-quality dimension.</summary>
    public required decimal ContractQualityWeight { get; init; }

    /// <summary>Weight of the risk/reward dimension.</summary>
    public required decimal RiskRewardWeight { get; init; }

    /// <summary>Weight of the historical-analogue dimension.</summary>
    public required decimal HistoricalAnalogueWeight { get; init; }

    /// <summary>Weight of the thesis-integrity dimension.</summary>
    public required decimal ThesisIntegrityWeight { get; init; }

    /// <summary>The seven weights in dimension order.</summary>
    public IReadOnlyList<decimal> All =>
    [
        MarketStructureWeight,
        SecurityStrengthWeight,
        TechnicalConfirmationWeight,
        ContractQualityWeight,
        RiskRewardWeight,
        HistoricalAnalogueWeight,
        ThesisIntegrityWeight,
    ];

    /// <summary>Sum of the seven weights; a valid set sums to one.</summary>
    public decimal TotalWeight => All.Sum();

    /// <summary>
    /// Digest of the version and the seven weights, taken with invariant formatting and no clock, so the same contract
    /// hashes the same tomorrow (<c>DEC-039</c>).
    /// </summary>
    public string Fingerprint
    {
        get
        {
            var builder = new StringBuilder();
            builder.Append(CultureInfo.InvariantCulture, $"{Version}|");

            foreach (var dimension in Enum.GetValues<MoifDimension>())
            {
                builder.Append(CultureInfo.InvariantCulture,
                    $"{dimension}={WeightOf(dimension).ToString("0.0000", CultureInfo.InvariantCulture)}|");
            }

            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
        }
    }

    /// <summary>
    /// The weighting the platform ships and applies (<c>DEC-115</c>): security strength and thesis integrity carry most
    /// of the opportunity score, contract selection and historical analogues least.
    /// </summary>
    public static MoifWeightSet Baseline { get; } = new()
    {
        Version = "MOIF-W1",
        Label = "PIQ baseline weights",
        MarketStructureWeight = MoifCompositeCalculator.MarketStructureWeight,
        SecurityStrengthWeight = MoifCompositeCalculator.SecurityStrengthWeight,
        TechnicalConfirmationWeight = MoifCompositeCalculator.TechnicalConfirmationWeight,
        ContractQualityWeight = MoifCompositeCalculator.ContractQualityWeight,
        RiskRewardWeight = MoifCompositeCalculator.RiskRewardWeight,
        HistoricalAnalogueWeight = MoifCompositeCalculator.HistoricalAnalogueWeight,
        ThesisIntegrityWeight = MoifCompositeCalculator.ThesisIntegrityWeight,
    };

    /// <summary>Reads one dimension's weight.</summary>
    /// <param name="dimension">Dimension to read.</param>
    /// <returns>The weight the composite multiplies that dimension's score by.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The dimension is not one of the seven.</exception>
    public decimal WeightOf(MoifDimension dimension) => dimension switch
    {
        MoifDimension.MarketStructure => MarketStructureWeight,
        MoifDimension.SecurityStrength => SecurityStrengthWeight,
        MoifDimension.TechnicalConfirmation => TechnicalConfirmationWeight,
        MoifDimension.ContractQuality => ContractQualityWeight,
        MoifDimension.RiskReward => RiskRewardWeight,
        MoifDimension.HistoricalAnalogue => HistoricalAnalogueWeight,
        MoifDimension.ThesisIntegrity => ThesisIntegrityWeight,
        _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, "Not a MOIF dimension."),
    };

    /// <summary>
    /// Creates a weight set from seven weights in dimension order, refusing one that does not sum to one or that leaves
    /// a dimension outside the documented band.
    /// </summary>
    /// <param name="version">Identifier of the set.</param>
    /// <param name="label">How the set describes itself.</param>
    /// <param name="weights">Weights in <see cref="MoifDimension"/> order.</param>
    /// <returns>The validated set.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The weights do not form a valid contract.</exception>
    public static MoifWeightSet Create(string version, string label, IReadOnlyList<decimal> weights)
    {
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(weights);

        if (weights.Count != Enum.GetValues<MoifDimension>().Length)
        {
            throw new ArgumentException("A weight set carries exactly seven weights.", nameof(weights));
        }

        var total = weights.Sum();
        if (Math.Abs(total - 1m) > SumTolerance)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"The weights sum to {total:0.0000}, not 1."),
                nameof(weights));
        }

        foreach (var weight in weights)
        {
            if (weight < MinimumDimensionWeight - SumTolerance || weight > MaximumDimensionWeight + SumTolerance)
            {
                throw new ArgumentException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"A dimension weight must sit between {MinimumDimensionWeight:0.00} and {MaximumDimensionWeight:0.00}; {weight:0.0000} does not."),
                    nameof(weights));
            }
        }

        return new MoifWeightSet
        {
            Version = version,
            Label = label,
            MarketStructureWeight = weights[0],
            SecurityStrengthWeight = weights[1],
            TechnicalConfirmationWeight = weights[2],
            ContractQualityWeight = weights[3],
            RiskRewardWeight = weights[4],
            HistoricalAnalogueWeight = weights[5],
            ThesisIntegrityWeight = weights[6],
        };
    }

    /// <summary>
    /// Names the version a proposal would create: the numeric suffix of <paramref name="version"/> advanced by one, so a
    /// proposal never silently reuses the version it would replace.
    /// </summary>
    /// <param name="version">Version the proposal was computed from.</param>
    /// <returns>The next version label, such as <c>MOIF-W2</c> for <c>MOIF-W1</c>.</returns>
    public static string NextVersion(string version)
    {
        ArgumentNullException.ThrowIfNull(version);

        var separator = version.LastIndexOf('-');
        var tail = separator < 0 ? version : version[(separator + 1)..];
        var digits = new string(tail.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray());

        if (digits.Length == 0 ||
            !int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            return string.Create(CultureInfo.InvariantCulture, $"{version}-next");
        }

        return string.Concat(version[..(version.Length - digits.Length)], (number + 1).ToString(CultureInfo.InvariantCulture));
    }
}
