using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// What comparing the recorded expectations with what actually happened produced (<c>WI-0034</c>): how much of it could be
/// measured, how far the numbers have been off, whether the platform's stated confidence matched the outcome, and the
/// confidence the record would justify next time.
/// </summary>
/// <remarks>
/// Every field is an absence when the evidence does not support it: an opportunity nobody wrote an expectation for has no
/// accuracy, and one whose expectations are all still open has no realised accuracy either — "we have not learned yet" is
/// a different statement from "we were 0 % accurate", and the analysis must not confuse them.
/// </remarks>
/// <param name="IsAssessable">Whether there is at least one resolved expectation with a non-zero value to measure against.</param>
/// <param name="ExpectedCount">Expectations on file.</param>
/// <param name="ResolvedCount">Expectations whose outcome is recorded.</param>
/// <param name="MeasuredCount">Resolved expectations carrying a non-zero expected value, and therefore a percentage.</param>
/// <param name="MeanAbsoluteErrorPercent">Mean of |variance| / |expected| over the measured rows, in percent.</param>
/// <param name="MeanVariancePercent">
/// Mean of variance / |expected| — the signed bias. A negative bias means the outcome ran below what was expected; it says
/// nothing about whether that was good, which is the direction <c>DEC-054</c> deliberately leaves to the status.
/// </param>
/// <param name="WorstMissPercent">Largest absolute miss among the measured rows.</param>
/// <param name="RealisedAccuracyPercent">100 minus the mean absolute error, floored at zero: how close the numbers came.</param>
/// <param name="PredictedConfidence">Confidence the composite stored when the expectation was governed, if one was supplied.</param>
/// <param name="CalibrationGapPoints">Predicted confidence minus realised accuracy; positive means the platform was over-confident.</param>
/// <param name="Verdict">One of <see cref="ForecastVarianceCalculator.NotAssessable"/>…<see cref="ForecastVarianceCalculator.Calibrated"/>.</param>
/// <param name="SuggestedConfidence">The confidence this record would support next time, or <c>null</c> when there is nothing to learn from.</param>
/// <param name="Rationale">The sentence a person reads, with the arithmetic in it.</param>
/// <param name="EvidenceFingerprint">Digest of the observations and the confidence, never of the clock (<c>DEC-039</c>).</param>
/// <param name="Evidence">The counted facts and the arithmetic, one line each.</param>
public sealed record ForecastVarianceAnalysis(
    bool IsAssessable,
    int ExpectedCount,
    int ResolvedCount,
    int MeasuredCount,
    decimal? MeanAbsoluteErrorPercent,
    decimal? MeanVariancePercent,
    decimal? WorstMissPercent,
    decimal? RealisedAccuracyPercent,
    decimal? PredictedConfidence,
    decimal? CalibrationGapPoints,
    string Verdict,
    decimal? SuggestedConfidence,
    string Rationale,
    string EvidenceFingerprint,
    IReadOnlyList<string> Evidence);

/// <summary>
/// Compares what the platform expected with what it recorded actually happening (<c>WI-0034</c>), in one pure function.
/// </summary>
/// <remarks>
/// <para>
/// <b>It reads the recorded variance, it does not recompute it.</b> The variance on a resolved expectation is the row
/// <c>WI-0089</c> wrote and <c>DEC-054</c> refuses to overwrite; an analysis that recalculated it would be judging a number
/// nobody recorded, and the two could disagree silently.
/// </para>
/// <para>
/// <b>It never edits a score.</b> <see cref="ForecastVarianceAnalysis.SuggestedConfidence"/> is a proposal about the *next*
/// expectation, derived from this one; applying it is a new recorded fact, not a rewrite of the confidence a past
/// assessment carried (<c>DEC-060</c>). The calibration band of ten points is what makes "calibrated" a range rather than
/// a coincidence.
/// </para>
/// </remarks>
public static class ForecastVarianceCalculator
{
    /// <summary>Verdict when nothing recorded can be measured.</summary>
    public const string NotAssessable = "NotAssessable";

    /// <summary>Verdict when the recorded confidence ran more than the band above the realised accuracy.</summary>
    public const string OverConfident = "OverConfident";

    /// <summary>Verdict when the recorded calibration ran more than the band below the realised accuracy.</summary>
    public const string UnderConfident = "UnderConfident";

    /// <summary>Verdict when the recorded confidence sits within the band of the realised accuracy.</summary>
    public const string Calibrated = "Calibrated";

    /// <summary>Verdict when no confidence was supplied to compare against.</summary>
    public const string Uncalibrated = "Uncalibrated";

    /// <summary>Points of gap inside which the stated confidence counts as calibrated.</summary>
    public const decimal CalibrationBandPoints = 10m;

    /// <summary>Analyses the recorded expectations of one opportunity.</summary>
    /// <param name="expectations">Expectation rows recorded against the opportunity, in any order.</param>
    /// <param name="predictedConfidence">Confidence the composite stored when the expectation was governed, when known.</param>
    /// <returns>The variance analysis, assessable or not, always with the reason.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expectations"/> is null.</exception>
    public static ForecastVarianceAnalysis Analyse(
        IEnumerable<ExpectationRecord> expectations,
        decimal? predictedConfidence)
    {
        ArgumentNullException.ThrowIfNull(expectations);

        var all = expectations.Where(expectation => expectation is not null).ToArray();
        var resolved = all.Where(ExpectationGovernanceCalculator.IsResolved).ToArray();

        // The percentage denominator is the expectation itself, so a zero expectation cannot carry one: it is counted as
        // resolved and left out of the arithmetic rather than treated as an infinite miss.
        var measured = resolved.Where(expectation => expectation.ExpectedValue != 0m).ToArray();

        if (measured.Length == 0)
        {
            var reason = all.Length == 0
                ? "no expectation has been recorded for this opportunity, so there is no forecast to be right or wrong about"
                : resolved.Length == 0
                    ? string.Create(
                        CultureInfo.InvariantCulture,
                        $"{all.Length} expectation(s) are recorded and none has an outcome yet, so nothing has happened to compare a forecast against")
                    : "the resolved expectations all expected zero, so none of them can carry a percentage error";

            return NotMeasurable(
                all.Length,
                resolved.Length,
                measured.Length,
                predictedConfidence,
                reason);
        }

        var absoluteErrors = measured
            .Select(expectation => Math.Abs(expectation.Variance) / Math.Abs(expectation.ExpectedValue) * 100m)
            .ToArray();

        var signedVariances = measured
            .Select(expectation => expectation.Variance / Math.Abs(expectation.ExpectedValue) * 100m)
            .ToArray();

        var meanAbsoluteError = Round(absoluteErrors.Average());
        var meanVariance = Round(signedVariances.Average());
        var worstMiss = Round(absoluteErrors.Max());
        var realisedAccuracy = Round(Math.Clamp(100m - meanAbsoluteError, 0m, 100m));

        var gap = predictedConfidence is { } confidence ? Round(confidence - realisedAccuracy) : (decimal?)null;

        var verdict = gap switch
        {
            null => Uncalibrated,
            > CalibrationBandPoints => OverConfident,
            < -CalibrationBandPoints => UnderConfident,
            _ => Calibrated,
        };

        var evidence = new List<string>
        {
            string.Create(
                CultureInfo.InvariantCulture,
                $"{all.Length} expectation(s) on file, {resolved.Length} resolved, {measured.Length} carrying a non-zero expectation"),
            string.Create(
                CultureInfo.InvariantCulture,
                $"mean absolute miss {Format(meanAbsoluteError)}%, signed bias {Format(meanVariance)}%, worst miss {Format(worstMiss)}%"),
            string.Create(
                CultureInfo.InvariantCulture,
                $"realised accuracy {Format(realisedAccuracy)}% (100 − {Format(meanAbsoluteError)})"),
            predictedConfidence is { } stated
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"recorded confidence {Format(stated)} against realised accuracy {Format(realisedAccuracy)}: gap {Format(gap!.Value)} points, judged {verdict} inside a {Format(CalibrationBandPoints)}-point band")
                : "no confidence score was supplied, so calibration is not judged",
        };

        var rationale = string.Create(
            CultureInfo.InvariantCulture,
            $"{resolved.Length} of {all.Length} recorded expectation(s) have an outcome, and {measured.Length} of those carry a non-zero expectation. Over them the forecast missed by {Format(meanAbsoluteError)}% on average, worst {Format(worstMiss)}%, with a signed bias of {Format(meanVariance)}% — the outcome ran {(meanVariance < 0m ? "below" : meanVariance > 0m ? "above" : "level with")} what was expected, which the status on each expectation records as a direction and not as good or bad. Realised accuracy is {Format(realisedAccuracy)}%{(gap is null ? ", and no recorded confidence is available to calibrate against" : $", and the recorded confidence of {Format(predictedConfidence!.Value)} sits {Format(gap.Value)} points away from it ({verdict})")}.");

        return new ForecastVarianceAnalysis(
            IsAssessable: true,
            ExpectedCount: all.Length,
            ResolvedCount: resolved.Length,
            MeasuredCount: measured.Length,
            MeanAbsoluteErrorPercent: meanAbsoluteError,
            MeanVariancePercent: meanVariance,
            WorstMissPercent: worstMiss,
            RealisedAccuracyPercent: realisedAccuracy,
            PredictedConfidence: predictedConfidence,
            CalibrationGapPoints: gap,
            Verdict: verdict,
            SuggestedConfidence: realisedAccuracy,
            Rationale: rationale,
            EvidenceFingerprint: Fingerprint(measured, predictedConfidence),
            Evidence: evidence);
    }

    private static ForecastVarianceAnalysis NotMeasurable(
        int expectedCount,
        int resolvedCount,
        int measuredCount,
        decimal? predictedConfidence,
        string reason) =>
        new(
            IsAssessable: false,
            ExpectedCount: expectedCount,
            ResolvedCount: resolvedCount,
            MeasuredCount: measuredCount,
            MeanAbsoluteErrorPercent: null,
            MeanVariancePercent: null,
            WorstMissPercent: null,
            RealisedAccuracyPercent: null,
            PredictedConfidence: predictedConfidence,
            CalibrationGapPoints: null,
            Verdict: NotAssessable,
            SuggestedConfidence: null,
            Rationale: string.Create(CultureInfo.InvariantCulture, $"The forecast cannot be judged: {reason}."),
            EvidenceFingerprint: Digest(string.Create(
                CultureInfo.InvariantCulture,
                $"not-assessable|{expectedCount}|{resolvedCount}|{measuredCount}|{predictedConfidence?.ToString("0.##", CultureInfo.InvariantCulture) ?? "none"}|{reason}")),
            Evidence: []);

    private static string Fingerprint(
        IReadOnlyList<ExpectationRecord> measured,
        decimal? predictedConfidence)
    {
        var builder = new StringBuilder();

        foreach (var expectation in measured
                     .OrderBy(expectation => expectation.ExpectationType, StringComparer.Ordinal)
                     .ThenBy(expectation => expectation.ExpectedValue))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"e|{expectation.ExpectationType}|{expectation.ExpectedValue}|{expectation.ActualValue}|{expectation.Variance}|{expectation.Status};");
        }

        // The clock is deliberately absent: the same expectations must hash the same tomorrow (DEC-039).
        builder.Append(CultureInfo.InvariantCulture,
            $"confidence|{predictedConfidence?.ToString("0.####", CultureInfo.InvariantCulture) ?? "none"}");

        return Digest(builder.ToString());
    }

    private static string Digest(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
