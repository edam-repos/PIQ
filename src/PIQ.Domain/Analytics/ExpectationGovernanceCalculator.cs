using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One scenario of the range the recorded expectations imply (WI-0026): a central value and the band
/// <see cref="BandHalfWidthSigmas"/> dispersion wide that surrounds it.
/// </summary>
/// <param name="Value">Central value of the scenario, in the unit the expectations were recorded in.</param>
/// <param name="LowerBound">Lower edge of the band around <paramref name="Value"/>.</param>
/// <param name="UpperBound">Upper edge of the band around <paramref name="Value"/>.</param>
public sealed record ExpectationScenario(decimal Value, decimal LowerBound, decimal UpperBound);

/// <summary>
/// What one expectation-governance analysis produced (WI-0026): the measure the latest recorded expectation set
/// is about, the anchor and dispersion those expectations imply, the three scenarios that follow from them, how
/// much of the record has resolved, and the fingerprint of the facts the analysis read.
/// </summary>
/// <param name="IsAssessable">Whether the recorded expectations could support a scenario range at all.</param>
/// <param name="ExpectationType">The analysed measure; empty when <paramref name="IsAssessable"/> is <c>false</c>.</param>
/// <param name="Anchor">Mean recorded expectation: the centre the record implies.</param>
/// <param name="Dispersion">One population standard deviation of the recorded expectations, floored.</param>
/// <param name="Bear">Lower scenario, or <c>null</c> when the record is not assessable.</param>
/// <param name="Base">Central scenario, or <c>null</c> when the record is not assessable.</param>
/// <param name="Bull">Upper scenario, or <c>null</c> when the record is not assessable.</param>
/// <param name="RealisedVariancePercent">Mean realised variance of the resolved expectations, in percent.</param>
/// <param name="ResolvedSharePercent">Share of the analysed expectations whose outcome is recorded.</param>
/// <param name="ExpectationCount">Expectations recorded for the analysed measure.</param>
/// <param name="ResolvedCount">Of those, how many have a recorded outcome.</param>
/// <param name="Rationale">Explanation produced alongside the numbers, by the same function.</param>
/// <param name="Evidence">One line per fact read, plus one line per scenario.</param>
/// <param name="EvidenceFingerprint">Digest of exactly the facts the numbers were derived from.</param>
public sealed record ExpectationScenarioResult(
    bool IsAssessable,
    string ExpectationType,
    decimal Anchor,
    decimal Dispersion,
    ExpectationScenario? Bear,
    ExpectationScenario? Base,
    ExpectationScenario? Bull,
    decimal? RealisedVariancePercent,
    decimal ResolvedSharePercent,
    int ExpectationCount,
    int ResolvedCount,
    string Rationale,
    IReadOnlyList<string> Evidence,
    string EvidenceFingerprint);

/// <summary>
/// Derives the scenario range the recorded expectations imply (WI-0026). The arithmetic determines the facts and
/// this function says what they are: the anchor is the mean of what was expected, the dispersion is how far the
/// recorded expectations sit from each other, and the three scenarios are the anchor moved by whole multiples of
/// that dispersion. Nothing here forecasts a price or claims a probability — a scenario is a statement about the
/// record, not about the future (<c>AGENTS.md</c> §2, DEC-026).
/// </summary>
/// <remarks>
/// <para>
/// <b>Analysed measure.</b> The measure is the <see cref="ExpectationRecord.ExpectationType"/> of the record with
/// the latest <see cref="ExpectationRecord.CreatedDate"/>; a tie on the date is broken by ordering the competing
/// types by ordinal and taking the first. Only records of that type are analysed, because a price target and a
/// revenue expectation are not two observations of one number.
/// </para>
/// <para>
/// <b>Anchor and dispersion.</b> The anchor is the arithmetic mean of the recorded expected values. The dispersion
/// is their population standard deviation, floored at <see cref="MinimumDispersionPercent"/> percent of the
/// absolute anchor: a set of expectations that all agree still has a range, and a zero-width band would claim a
/// certainty nothing in the record supports. The floor is deliberately non-zero for that reason.
/// </para>
/// <para>
/// <b>Scenarios.</b> <c>Base</c> is the anchor, <c>Bull</c> is the anchor displaced upwards by
/// <see cref="BullDisplacementSigmas"/> dispersion(s) and <c>Bear</c> is the anchor displaced downwards by the
/// same amount. Each carries a band of <see cref="BandHalfWidthSigmas"/> dispersion either side of its value, so
/// <c>LowerBound &lt;= Value &lt;= UpperBound</c> always holds. Every value is rounded to two decimals away from
/// zero, and the band is built around the rounded scenario value for the same reason.
/// </para>
/// <para>
/// <b>Resolved share.</b> An expectation has resolved when <see cref="ExpectationRecord.ActualValue"/> is not zero
/// — an outcome was recorded, whatever it was — or when <see cref="ExpectationRecord.Status"/> is non-empty and is
/// neither <c>Pending</c> nor <c>Open</c>, compared case-insensitively. The share is the resolved count over the
/// analysed count, in percent.
/// </para>
/// <para>
/// <b>Realised variance.</b> The mean of <c>(Actual − Expected) / |Expected| × 100</c> over the resolved records
/// whose expected value is non-zero. A percentage against a zero base is not a number, so those records are
/// excluded and the field is <c>null</c> when none qualify.
/// </para>
/// <para>
/// <b>Not assessable.</b> Fewer than <see cref="MinimumExpectations"/> analysed record is not a scenario set. In
/// that case every numeric field is zero or <c>null</c>, the expectation type is empty and the rationale names
/// what was missing — never a zero presented as a finding (<c>thesis health</c> precedent, DEC-042).
/// </para>
/// <para>
/// <b>What counts as a recorded expectation.</b> Every <see cref="ExpectationRecord"/> carries an expected value
/// by construction, and a zero expected value is still a recorded expectation: the record states that zero was
/// expected, which is a fact about the record rather than an absence of one. Such a record is therefore assessable
/// and counts towards <see cref="MinimumExpectations"/>; it is only the realised-variance percentage that must
/// exclude it, because a percentage against a zero base has no meaning. When the anchor itself is zero the
/// dispersion floor is zero as well, so the scenarios collapse onto the anchor — an all-zero expectation set
/// carries no scale to spread across.
/// </para>
/// <para>
/// <b>Determinism.</b> The evidence is fingerprinted from the analysed type, every analysed record's date, type,
/// expected value, actual value and status, and the computed anchor and dispersion. No clock value enters the
/// digest, so recomputing from the same recorded facts is byte-identical (DEC-033).
/// </para>
/// </remarks>
public static class ExpectationGovernanceCalculator
{
    /// <summary>Dispersion multiple by which the bull scenario is displaced above the anchor, and the bear below it.</summary>
    public const decimal BullDisplacementSigmas = 2m;

    /// <summary>Dispersion multiple forming the half-width of the band around each scenario's value.</summary>
    public const decimal BandHalfWidthSigmas = 0.5m;

    /// <summary>
    /// Floor on the dispersion, as a percentage of the absolute anchor. A set of expectations that all agree would
    /// otherwise produce a zero-width band, which reads as a claim of certainty the record cannot support.
    /// </summary>
    public const decimal MinimumDispersionPercent = 5m;

    /// <summary>Fewest expectations of one measure that can support a scenario range.</summary>
    public const int MinimumExpectations = 1;

    /// <summary>Computes the anchor, dispersion, scenarios and realised-variance reading from recorded expectations.</summary>
    /// <param name="expectations">Expectation records recorded against one opportunity.</param>
    /// <returns>The scenario range the recorded expectations imply, with its reasoning and evidence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expectations"/> is null.</exception>
    public static ExpectationScenarioResult Compute(IEnumerable<ExpectationRecord> expectations)
    {
        ArgumentNullException.ThrowIfNull(expectations);

        // A total order over every fact, so the same record set always yields the same fingerprint: the sort is by
        // the record's own values and never by the order the caller happened to enumerate them in.
        var recorded = expectations
            .OrderBy(record => record.CreatedDate)
            .ThenBy(record => record.ExpectationType, StringComparer.Ordinal)
            .ThenBy(record => record.ExpectedValue)
            .ThenBy(record => record.ActualValue)
            .ThenBy(record => record.Status, StringComparer.Ordinal)
            .ToArray();

        if (recorded.Length == 0)
        {
            return NotAssessable("No expectation is recorded, so there is no measure to analyse.");
        }

        var analysedType = recorded
            .OrderByDescending(record => record.CreatedDate)
            .ThenBy(record => record.ExpectationType, StringComparer.Ordinal)
            .First()
            .ExpectationType;

        var analysed = recorded
            .Where(record => string.Equals(record.ExpectationType, analysedType, StringComparison.Ordinal))
            .ToArray();

        if (analysed.Length < MinimumExpectations)
        {
            return NotAssessable(string.Create(
                CultureInfo.InvariantCulture,
                $"{analysed.Length} expectation(s) of measure '{analysedType}' is fewer than the {MinimumExpectations} required to derive a scenario range."));
        }

        var anchor = Round(analysed.Average(record => record.ExpectedValue));
        var rawDispersion = RawDispersion(analysed);
        var floor = Math.Abs(anchor) * MinimumDispersionPercent / 100m;
        var dispersion = Round(Math.Max(rawDispersion, floor));

        var halfBand = dispersion * BandHalfWidthSigmas;
        var displacement = dispersion * BullDisplacementSigmas;

        var baseValue = anchor;
        var bullValue = Round(anchor + displacement);
        var bearValue = Round(anchor - displacement);

        // Each band is built around the rounded value the scenario reports, so the ordering invariant is exact for
        // the numbers a reader sees rather than only for the unrounded ones behind them.
        var baseScenario = new ExpectationScenario(baseValue, Round(baseValue - halfBand), Round(baseValue + halfBand));
        var bullScenario = new ExpectationScenario(bullValue, Round(bullValue - halfBand), Round(bullValue + halfBand));
        var bearScenario = new ExpectationScenario(bearValue, Round(bearValue - halfBand), Round(bearValue + halfBand));

        var resolved = analysed.Where(IsResolved).ToArray();
        var resolvedShare = Round((decimal)resolved.Length * 100m / analysed.Length);
        var realisedVariance = MeanRealisedVariance(resolved);

        var evidence = new List<string>(analysed.Length + 3);
        foreach (var record in analysed)
        {
            evidence.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{record.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} | {record.ExpectationType} | expected {Format(record.ExpectedValue)} | actual {Format(record.ActualValue)} | status {StatusLabel(record)}"));
        }

        evidence.Add(ScenarioLine("Bear", bearScenario));
        evidence.Add(ScenarioLine("Base", baseScenario));
        evidence.Add(ScenarioLine("Bull", bullScenario));

        var rationale = BuildRationale(
            analysedType,
            analysed.Length,
            anchor,
            dispersion,
            floor,
            rawDispersion < floor,
            baseScenario,
            bearScenario,
            bullScenario,
            resolved.Length,
            resolvedShare,
            realisedVariance);

        return new ExpectationScenarioResult(
            IsAssessable: true,
            ExpectationType: analysedType,
            Anchor: anchor,
            Dispersion: dispersion,
            Bear: bearScenario,
            Base: baseScenario,
            Bull: bullScenario,
            RealisedVariancePercent: realisedVariance,
            ResolvedSharePercent: resolvedShare,
            ExpectationCount: analysed.Length,
            ResolvedCount: resolved.Length,
            Rationale: rationale,
            Evidence: evidence,
            EvidenceFingerprint: Fingerprint(analysedType, analysed, anchor, dispersion));
    }

    /// <summary>
    /// Population standard deviation of the analysed expected values, computed from the unrounded mean and rounded
    /// once by the caller. Fewer than two values has no dispersion.
    /// </summary>
    private static decimal RawDispersion(IReadOnlyList<ExpectationRecord> analysed)
    {
        if (analysed.Count < 2)
        {
            return 0m;
        }

        var mean = analysed.Average(record => record.ExpectedValue);
        var sumOfSquares = analysed.Sum(record => (record.ExpectedValue - mean) * (record.ExpectedValue - mean));

        return (decimal)Math.Sqrt((double)(sumOfSquares / analysed.Count));
    }

    /// <summary>
    /// Whether the record of an expectation holds an outcome, per the documented predicate: a non-zero realised value,
    /// or a status other than pending or open. It is public because the submission path asks the same question — a new
    /// expectation duplicates only a row that has not been resolved yet — and two answers to "is this resolved" would
    /// disagree the first time one of them was edited.
    /// </summary>
    /// <param name="record">Recorded expectation.</param>
    /// <returns><c>true</c> when an outcome is recorded on the row.</returns>
    public static bool IsResolved(ExpectationRecord record) =>
        record.ActualValue != 0m ||
        (!string.IsNullOrWhiteSpace(record.Status) &&
         !string.Equals(record.Status, "Pending", StringComparison.OrdinalIgnoreCase) &&
         !string.Equals(record.Status, "Open", StringComparison.OrdinalIgnoreCase));

    /// <summary>Mean realised variance over the resolved expectations whose expected value is a usable base.</summary>
    private static decimal? MeanRealisedVariance(IReadOnlyList<ExpectationRecord> resolved)
    {
        var measurable = resolved.Where(record => Math.Abs(record.ExpectedValue) > 0m).ToArray();
        if (measurable.Length == 0)
        {
            // A percentage against a zero base is not a number: reporting zero would read as "in line".
            return null;
        }

        var total = measurable.Sum(record =>
            (record.ActualValue - record.ExpectedValue) / Math.Abs(record.ExpectedValue) * 100m);

        return Round(total / measurable.Length);
    }

    private static string BuildRationale(
        string analysedType,
        int expectationCount,
        decimal anchor,
        decimal dispersion,
        decimal floor,
        bool floorApplied,
        ExpectationScenario baseScenario,
        ExpectationScenario bearScenario,
        ExpectationScenario bullScenario,
        int resolvedCount,
        decimal resolvedShare,
        decimal? realisedVariance)
    {
        var builder = new StringBuilder();

        builder.Append(CultureInfo.InvariantCulture,
            $"{expectationCount} '{analysedType}' expectation(s) analysed. Anchor {Format(anchor)} is the mean recorded expectation; dispersion {Format(dispersion)} is the population standard deviation of the recorded values");
        builder.Append(floorApplied
            ? string.Create(CultureInfo.InvariantCulture, $", floored at {Format(floor)} ({MinimumDispersionPercent:0.##}% of the anchor) because the recorded values agree more closely than that.")
            : ".");

        // WAVE-5.2 (WI-0304, DEC-191): at a zero anchor the percentage floor degenerates to zero. The read says so rather than
        // serving a silent zero-width band: the platform keeps whatever spread the record holds, and where there is none the
        // scenarios collapse onto the anchor instead of inventing a scale.
        if (anchor == 0m)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $" The anchor is zero, so the {MinimumDispersionPercent:0.##}% floor is zero as well: the dispersion is the recorded spread itself, and where every expectation agrees the three scenarios collapse onto the anchor rather than a fabricated band.");
        }
        builder.Append(CultureInfo.InvariantCulture,
            $" Base {Format(baseScenario.Value)} (band {Format(baseScenario.LowerBound)} to {Format(baseScenario.UpperBound)}), bull {Format(bullScenario.Value)} and bear {Format(bearScenario.Value)} displaced by {BullDisplacementSigmas:0.##} dispersion(s).");
        builder.Append(CultureInfo.InvariantCulture,
            $" {resolvedCount} of {expectationCount} expectation(s) ({Format(resolvedShare)}%) have a recorded outcome.");
        builder.Append(realisedVariance is null
            ? " No resolved expectation has a non-zero expected value, so a realised variance cannot be expressed in percent."
            : string.Create(CultureInfo.InvariantCulture, $" Mean realised variance over the measurable resolved outcome(s) is {Format(realisedVariance.Value)}%."));

        return builder.ToString();
    }

    /// <summary>One evidence line for a scenario.</summary>
    private static string ScenarioLine(string name, ExpectationScenario scenario) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{name} | value {Format(scenario.Value)} | band {Format(scenario.LowerBound)} to {Format(scenario.UpperBound)}");

    /// <summary>How the record names the status of an expectation; an absent status is named as absent.</summary>
    private static string StatusLabel(ExpectationRecord record) =>
        string.IsNullOrWhiteSpace(record.Status) ? "(none)" : record.Status;

    /// <summary>The result that says the record cannot support a scenario range, with no number invented in its place.</summary>
    private static ExpectationScenarioResult NotAssessable(string missing)
    {
        var rationale = string.Concat(
            "Not assessable: ",
            missing,
            string.Create(
                CultureInfo.InvariantCulture,
                $" At least {MinimumExpectations} recorded expectation of one measure is required before an anchor, a dispersion and a scenario range can be derived."));

        return new ExpectationScenarioResult(
            IsAssessable: false,
            ExpectationType: string.Empty,
            Anchor: 0m,
            Dispersion: 0m,
            Bear: null,
            Base: null,
            Bull: null,
            RealisedVariancePercent: null,
            ResolvedSharePercent: 0m,
            ExpectationCount: 0,
            ResolvedCount: 0,
            Rationale: rationale,
            Evidence: [],
            EvidenceFingerprint: Fingerprint(string.Empty, [], 0m, 0m));
    }

    /// <summary>
    /// Digest of exactly the facts the analysis read: the analysed type, every analysed record's date, type,
    /// expected value, actual value and status, and the anchor and dispersion that were derived. No clock value
    /// enters it, so an unchanged record reproduces the fingerprint byte for byte (DEC-033).
    /// </summary>
    private static string Fingerprint(
        string analysedType,
        IReadOnlyList<ExpectationRecord> analysed,
        decimal anchor,
        decimal dispersion)
    {
        if (analysed.Count == 0)
        {
            return Convert.ToHexStringLower(SHA256.HashData("expectation-governance|empty"u8));
        }

        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"type|{analysedType};");
        builder.Append(CultureInfo.InvariantCulture, $"anchor|{anchor:0.####}|dispersion|{dispersion:0.####};");

        foreach (var record in analysed)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"exp|{record.CreatedDate.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture)}|{record.ExpectationType}|{record.ExpectedValue:0.####}|{record.ActualValue:0.####}|{record.Status};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    /// <summary>Rounds every published expectation number to two decimals, away from zero.</summary>
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>Formats a value for an evidence line or a rationale.</summary>
    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
