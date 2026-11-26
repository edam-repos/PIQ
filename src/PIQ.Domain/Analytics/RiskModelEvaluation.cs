using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// How the recorded rows were divided into a training set and a hold-out (<c>WI-0141</c>, <c>DEC-113</c>).
/// </summary>
/// <remarks>
/// <b>The split is by time, and the rows in between are dropped.</b> Every training row's forward window ends before the
/// hold-out's first forward window starts, so a model cannot be judged on a period it was fitted on. The rows in between
/// are an embargo: their outcomes overlap the hold-out's period, so they belong to neither set. A random shuffle would
/// put next week's outcome in today's training set and report an accuracy the platform does not have.
/// </remarks>
/// <param name="TrainingRows">Rows the model was fitted on.</param>
/// <param name="HoldOutRows">Rows the model was judged on.</param>
/// <param name="EmbargoedRows">Rows whose outcome window overlaps the hold-out and therefore belong to neither set.</param>
/// <param name="HoldOutStartsOn">First forward session of the hold-out period.</param>
/// <param name="TrainingEndsBy">Last forward session of any training row; strictly before <paramref name="HoldOutStartsOn"/>.</param>
public sealed record ModelSplit(
    int TrainingRows,
    int HoldOutRows,
    int EmbargoedRows,
    DateTime HoldOutStartsOn,
    DateTime TrainingEndsBy);

/// <summary>
/// One band of the hold-out ordered by the model's own estimate (<c>WI-0141</c>): what it predicted and what the record
/// showed, so "calibrated" is a comparison rather than a claim.
/// </summary>
/// <param name="Band">How the band is labelled, such as <c>low third</c>.</param>
/// <param name="Rows">Hold-out rows in the band.</param>
/// <param name="MeanPredicted">Mean estimate of the rows in the band, percent.</param>
/// <param name="MeanRealised">Mean recorded forward volatility of the rows in the band, percent.</param>
public sealed record CalibrationBucket(
    string Band,
    int Rows,
    decimal MeanPredicted,
    decimal MeanRealised);

/// <summary>
/// What fitting the platform's model over the recorded rows produced (<c>WI-0141</c>, <c>WI-0142</c>): the split, the
/// coefficients, the hold-out error and the bands that show where the error sits.
/// </summary>
/// <remarks>
/// <para>
/// <b>The error is the claim.</b> A served estimate is this model's prediction with
/// <see cref="HoldOutMeanAbsoluteError"/> beside it; without a hold-out there is no estimate to serve and
/// <see cref="IsAssessable"/> is <c>false</c> with the reason. The baseline is the error of always predicting the training
/// mean, so a reader can see whether the three features earned their place at all.
/// </para>
/// <para>
/// <b>It is an estimate of risk, never of price.</b> The target is the recorded forward volatility of a window — a
/// risk quantity — and nothing in this result is a target price, a rating or a recommendation (<c>DEC-111</c>).
/// </para>
/// </remarks>
/// <param name="IsAssessable">Whether the recorded rows supported a fit and a hold-out.</param>
/// <param name="Reason">Why no fit was possible, or <c>null</c> when one was.</param>
/// <param name="Split">How the rows were divided, when a split was possible.</param>
/// <param name="Fit">The fitted model, when one was.</param>
/// <param name="HoldOutMeanAbsoluteError">Mean absolute error on the hold-out, in percentage points of volatility.</param>
/// <param name="HoldOutRootMeanSquaredError">Root mean squared error on the hold-out, same units.</param>
/// <param name="BaselineMeanAbsoluteError">Hold-out error of always predicting the training mean, same units.</param>
/// <param name="HoldOutBias">Mean signed error (predicted minus realised); positive means the model over-stated risk.</param>
/// <param name="Buckets">The hold-out divided into bands by the model's own estimate.</param>
/// <param name="Rationale">The sentence a person reads, with the split and the error in it.</param>
/// <param name="EvidenceFingerprint">Digest of the rows, the split, the coefficients and the penalty; never of the clock.</param>
public sealed record RiskModelEvaluation(
    bool IsAssessable,
    string? Reason,
    ModelSplit? Split,
    RidgeFit? Fit,
    decimal? HoldOutMeanAbsoluteError,
    decimal? HoldOutRootMeanSquaredError,
    decimal? BaselineMeanAbsoluteError,
    decimal? HoldOutBias,
    IReadOnlyList<CalibrationBucket> Buckets,
    string Rationale,
    string EvidenceFingerprint);

/// <summary>
/// Fits and judges the platform's risk model over the rows the record supports (<c>WI-0141</c>, <c>DEC-113</c>).
/// </summary>
/// <remarks>
/// One pure function decides what the wave may claim: the split, the coefficients and the hold-out error. The floors are
/// deliberately high enough that a fit over a handful of rows is refused rather than reported with a wide error — a
/// number fitted on a fixture is a result about the fixture, and the wave says so instead of dressing it up
/// (<c>DEC-104</c>, <c>DEC-111</c>).
/// </remarks>
public static class RiskModelCalculator
{
    /// <summary>Rows a fit needs before it is attempted at all.</summary>
    public const int MinimumRows = 26;

    /// <summary>Rows the fit itself needs.</summary>
    public const int MinimumTrainingRows = 18;

    /// <summary>Rows the hold-out needs before an error is stated.</summary>
    public const int MinimumHoldOutRows = 8;

    /// <summary>Share of the rows the hold-out keeps, rounded to the nearest row.</summary>
    public const decimal HoldOutShare = 0.30m;

    /// <summary>The order the three features are reported in: trailing volatility, drawdown and momentum.</summary>
    public static IReadOnlyList<string> FeatureNames { get; } = ["trailing volatility", "trailing drawdown", "trailing momentum"];

    /// <summary>Fits the model over the recorded rows and judges it on a hold-out that starts later.</summary>
    /// <param name="set">Rows and the coverage they came from.</param>
    /// <param name="lambda">Ridge penalty.</param>
    /// <returns>The evaluation, assessable or not, always with the reason.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is null.</exception>
    public static RiskModelEvaluation Evaluate(ModelTrainingSet set, decimal lambda = RidgeRegression.DefaultLambda)
    {
        ArgumentNullException.ThrowIfNull(set);

        var rows = set.Observations;
        if (rows.Count < MinimumRows)
        {
            return NotAssessable(
                set,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The record supports {rows.Count} window(s); a fit and a hold-out need at least {MinimumRows} ({MinimumTrainingRows} to fit on and {MinimumHoldOutRows} to judge with), and {set.Coverage.MembersWithWindows} of {set.Coverage.Members} member(s) supplied any."),
                lambda);
        }

        var holdOutRows = Math.Max(MinimumHoldOutRows, (int)Math.Round(rows.Count * HoldOutShare, MidpointRounding.AwayFromZero));

        while (holdOutRows > MinimumHoldOutRows && rows.Count - holdOutRows < MinimumTrainingRows)
        {
            holdOutRows--;
        }

        if (rows.Count - holdOutRows < MinimumTrainingRows)
        {
            return NotAssessable(
                set,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The record supports {rows.Count} window(s), which leaves {rows.Count - holdOutRows} to fit on once {holdOutRows} are held out; a fit needs {MinimumTrainingRows}."),
                lambda);
        }

        var boundary = rows[rows.Count - holdOutRows].TargetStart;
        var holdOut = rows.Where(row => row.TargetStart >= boundary).ToArray();

        // The embargo: a training row whose forward window has not ended before the hold-out period begins would share
        // an outcome with it, so it is dropped rather than moved.
        var training = rows.Where(row => row.TargetEnd < boundary).ToArray();
        var embargoed = rows.Count - holdOut.Length - training.Length;

        if (training.Length < MinimumTrainingRows || holdOut.Length < MinimumHoldOutRows)
        {
            return NotAssessable(
                set,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The time-ordered split leaves {training.Length} training and {holdOut.Length} hold-out row(s) around {boundary:yyyy-MM-dd}, below the {MinimumTrainingRows}/{MinimumHoldOutRows} floors; the record's windows overlap too closely to separate the periods."),
                lambda);
        }

        var fit = RidgeRegression.Fit(
            training.Select(row => row.Features).ToArray(),
            training.Select(row => row.ForwardVolatilityPercent).ToArray(),
            lambda);

        var predictions = holdOut.Select(row => fit.Predict(row.Features)).ToArray();
        var realised = holdOut.Select(row => row.ForwardVolatilityPercent).ToArray();

        var absolute = predictions
            .Select((prediction, index) => Math.Abs(prediction - realised[index]))
            .ToArray();

        var meanAbsoluteError = Round(absolute.Average());
        var rootMeanSquared = Round((decimal)Math.Sqrt((double)absolute.Select((error, index) => error * error).Average()));

        var trainingMean = Round(training.Select(row => row.ForwardVolatilityPercent).Average());
        var baseline = Round(holdOut.Select(row => Math.Abs(row.ForwardVolatilityPercent - trainingMean)).Average());
        var bias = Round(predictions.Select((prediction, index) => prediction - realised[index]).Average());

        var split = new ModelSplit(
            training.Length,
            holdOut.Length,
            embargoed,
            boundary,
            training.Max(row => row.TargetEnd));

        var buckets = Bucket(predictions, realised);

        var rationale = string.Create(
            CultureInfo.InvariantCulture,
            $"Fitted on {training.Length} recorded window(s) whose forward period ends by {split.TrainingEndsBy:yyyy-MM-dd}, judged on {holdOut.Length} window(s) whose period starts on or after {boundary:yyyy-MM-dd}, with {embargoed} window(s) embargoed in between. Hold-out mean absolute error {Format(meanAbsoluteError)} percentage points of annualised volatility against a baseline of {Format(baseline)} from always predicting the training mean; root mean squared error {Format(rootMeanSquared)}; mean signed error {Format(bias)} points. The target is recorded forward volatility, not a price.");

        return new RiskModelEvaluation(
            IsAssessable: true,
            Reason: null,
            Split: split,
            Fit: fit,
            HoldOutMeanAbsoluteError: meanAbsoluteError,
            HoldOutRootMeanSquaredError: rootMeanSquared,
            BaselineMeanAbsoluteError: baseline,
            HoldOutBias: bias,
            Buckets: buckets,
            Rationale: rationale,
            EvidenceFingerprint: Fingerprint(rows, fit, lambda, split));
    }

    private static IReadOnlyList<CalibrationBucket> Bucket(IReadOnlyList<decimal> predictions, IReadOnlyList<decimal> realised)
    {
        var ordered = predictions
            .Select((prediction, index) => (Prediction: prediction, Realised: realised[index]))
            .OrderBy(pair => pair.Prediction)
            .ToArray();

        var bands = ordered.Length < 3 ? 1 : 3;
        string[] labels = bands == 1 ? ["all hold-out rows"] : ["low third", "middle third", "high third"];

        var buckets = new List<CalibrationBucket>(bands);
        var start = 0;

        for (var band = 0; band < bands; band++)
        {
            var size = (ordered.Length - start) / (bands - band);
            var slice = ordered[start..(start + size)];
            start += size;

            buckets.Add(new CalibrationBucket(
                labels[band],
                slice.Length,
                Round(slice.Average(pair => pair.Prediction)),
                Round(slice.Average(pair => pair.Realised))));
        }

        return buckets;
    }

    private static RiskModelEvaluation NotAssessable(ModelTrainingSet set, string reason, decimal lambda) =>
        new(
            IsAssessable: false,
            Reason: reason,
            Split: null,
            Fit: null,
            HoldOutMeanAbsoluteError: null,
            HoldOutRootMeanSquaredError: null,
            BaselineMeanAbsoluteError: null,
            HoldOutBias: null,
            Buckets: [],
            Rationale: string.Create(CultureInfo.InvariantCulture, $"No risk estimate is served: {reason} The estimate would be a result about this record at this size, not about the security."),
            EvidenceFingerprint: Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(
                CultureInfo.InvariantCulture,
                $"not-assessable|{set.Observations.Count}|{set.Coverage.Members}|{set.Coverage.WindowSessions}|{set.Coverage.HorizonSessions}|{lambda:0.####}|{reason}")))));

    private static string Fingerprint(
        IReadOnlyList<ModelObservation> rows,
        RidgeFit fit,
        decimal lambda,
        ModelSplit split)
    {
        var builder = new StringBuilder();

        foreach (var row in rows)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"row|{row.OpportunityId:N}|{row.WindowEnd:yyyy-MM-dd}|{row.TargetStart:yyyy-MM-dd}|{row.TrailingVolatilityPercent:0.####}|{row.TrailingDrawdownPercent:0.####}|{row.TrailingMomentumPercent:0.####}|{row.ForwardVolatilityPercent:0.####};");
        }

        builder.Append(CultureInfo.InvariantCulture,
            $"split|{split.TrainingRows}|{split.HoldOutRows}|{split.EmbargoedRows}|{split.HoldOutStartsOn:yyyy-MM-dd}|lambda|{lambda:0.####}|");

        // The coefficients are the artifact: the digest covers them, so a served number can be tied to the model that
        // produced it without claiming the fit is bit-reproducible on another runtime (DEC-113).
        builder.Append(fit.Fingerprint);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static decimal Round(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);

    private static string Format(decimal value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
