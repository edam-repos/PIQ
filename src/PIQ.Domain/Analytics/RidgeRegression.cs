using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// A fitted linear model over standardised features (<c>WI-0141</c>, <c>DEC-112</c>): the platform's own arithmetic, not a
/// package's.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why it is hand-written.</b> A ridge regression on three standardised features is a small, testable piece of
/// arithmetic; the platform declined <c>ML.NET</c> for this session because a package is a licence, a delivery and a
/// disposal that must be signed off before it is referenced (<c>DEC-096</c> shape), and nothing the wave needs requires
/// it. The trade is explicit: a package would bring a wider model surface, and this brings arithmetic the platform must
/// test — which it does.
/// </para>
/// <para>
/// <b>Deterministic by construction.</b> The fit standardises on the training means and population deviations, centres
/// the target, adds the ridge penalty to the diagonal and solves the normal equations by Gaussian elimination with
/// partial pivoting. There is no seed, no sampling and no concurrency, so the same rows and the same
/// <see cref="Lambda"/> produce the same coefficients on any machine; <see cref="Fingerprint"/> digests them together
/// with the standardisation, so a stored result can be checked rather than trusted.
/// </para>
/// </remarks>
/// <param name="Intercept">Mean of the training targets, the model's prediction at the training mean features.</param>
/// <param name="Coefficients">One coefficient per feature, in the order the features were supplied, in standardised space.</param>
/// <param name="FeatureMeans">Mean of each feature over the training rows.</param>
/// <param name="FeatureScales">Population standard deviation of each feature, floored where the feature was constant.</param>
/// <param name="Lambda">Ridge penalty applied to the standardised normal equations.</param>
/// <param name="TrainingRows">Rows the fit read.</param>
/// <param name="Fingerprint">Digest of the standardisation, the coefficients, the penalty and the row count.</param>
public sealed record RidgeFit(
    decimal Intercept,
    IReadOnlyList<decimal> Coefficients,
    IReadOnlyList<decimal> FeatureMeans,
    IReadOnlyList<decimal> FeatureScales,
    decimal Lambda,
    int TrainingRows,
    string Fingerprint)
{
    /// <summary>Predicts the target for one raw feature vector.</summary>
    /// <param name="features">Raw feature values, in the order the model was fitted on.</param>
    /// <returns>The prediction, rounded to four places.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="features"/> is null.</exception>
    /// <exception cref="ArgumentException">The vector does not match the model's feature count.</exception>
    public decimal Predict(IReadOnlyList<decimal> features)
    {
        ArgumentNullException.ThrowIfNull(features);

        if (features.Count != Coefficients.Count)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"The model was fitted on {Coefficients.Count} feature(s); {features.Count} were supplied."),
                nameof(features));
        }

        var prediction = Intercept;

        for (var index = 0; index < features.Count; index++)
        {
            var standardised = (features[index] - FeatureMeans[index]) / FeatureScales[index];
            prediction += Coefficients[index] * standardised;
        }

        return Math.Round(prediction, 4, MidpointRounding.AwayFromZero);
    }
}

/// <summary>
/// Fits <see cref="RidgeFit"/> over recorded rows (<c>WI-0141</c>): the closed-form ridge solution, written out because
/// the platform owns the arithmetic.
/// </summary>
public static class RidgeRegression
{
    /// <summary>Smallest standard deviation a standardisation may divide by, so a constant feature cannot divide by zero.</summary>
    public const decimal ScaleFloor = 0.000001m;

    /// <summary>Default ridge penalty, applied to the standardised normal equations.</summary>
    public const decimal DefaultLambda = 1.0m;

    /// <summary>Fits the model.</summary>
    /// <param name="features">One raw feature vector per row.</param>
    /// <param name="targets">One target per row, in the same order.</param>
    /// <param name="lambda">Ridge penalty; a negative value is refused.</param>
    /// <returns>The fitted model.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">There are no rows, the counts disagree, or the penalty is negative.</exception>
    public static RidgeFit Fit(
        IReadOnlyList<IReadOnlyList<decimal>> features,
        IReadOnlyList<decimal> targets,
        decimal lambda = DefaultLambda)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(targets);

        if (features.Count == 0 || features.Count != targets.Count)
        {
            throw new ArgumentException(
                "A ridge fit needs at least one row, and one target per row.",
                nameof(features));
        }

        if (lambda < 0m)
        {
            throw new ArgumentException("The ridge penalty cannot be negative.", nameof(lambda));
        }

        var width = features[0].Count;
        if (width == 0 || features.Any(row => row.Count != width))
        {
            throw new ArgumentException("Every row must carry the same, non-zero number of features.", nameof(features));
        }

        var means = new decimal[width];
        var scales = new decimal[width];

        for (var column = 0; column < width; column++)
        {
            var values = features.Select(row => row[column]).ToArray();
            means[column] = Math.Round(values.Average(), 6, MidpointRounding.AwayFromZero);
            scales[column] = Math.Max(ScaleFloor, MoifScoring.StandardDeviation(values));
        }

        var meanTarget = targets.Average();

        // The normal equations over the standardised design: (ZᵀZ + λI)·β = Zᵀ(y − ȳ).
        var matrix = new double[width, width];
        var vector = new double[width];

        for (var row = 0; row < features.Count; row++)
        {
            var standardised = new double[width];

            for (var column = 0; column < width; column++)
            {
                standardised[column] = (double)((features[row][column] - means[column]) / scales[column]);
            }

            var residual = (double)(targets[row] - meanTarget);

            for (var first = 0; first < width; first++)
            {
                vector[first] += standardised[first] * residual;

                for (var second = 0; second < width; second++)
                {
                    matrix[first, second] += standardised[first] * standardised[second];
                }
            }
        }

        for (var diagonal = 0; diagonal < width; diagonal++)
        {
            matrix[diagonal, diagonal] += (double)lambda;
        }

        var coefficients = Solve(matrix, vector);

        var rounded = new decimal[width];
        for (var index = 0; index < width; index++)
        {
            rounded[index] = Math.Round((decimal)coefficients[index], 6, MidpointRounding.AwayFromZero);
        }

        var intercept = Math.Round(meanTarget, 6, MidpointRounding.AwayFromZero);

        return new RidgeFit(
            intercept,
            rounded,
            means,
            scales,
            lambda,
            features.Count,
            Fingerprint(rounded, means, scales, intercept, lambda, features.Count));
    }

    /// <summary>
    /// Solves a small dense linear system by Gaussian elimination with partial pivoting. A singular system (which a
    /// non-negative ridge penalty makes impossible, and a zero penalty could expose) throws rather than returning a
    /// made-up answer.
    /// </summary>
    private static double[] Solve(double[,] matrix, double[] vector)
    {
        var size = vector.Length;
        var working = (double[,])matrix.Clone();
        var solution = (double[])vector.Clone();

        for (var pivot = 0; pivot < size; pivot++)
        {
            var best = pivot;
            for (var row = pivot + 1; row < size; row++)
            {
                if (Math.Abs(working[row, pivot]) > Math.Abs(working[best, pivot]))
                {
                    best = row;
                }
            }

            if (Math.Abs(working[best, pivot]) < 1e-12)
            {
                throw new InvalidOperationException("The normal equations are singular; the ridge penalty is zero and a feature is collinear.");
            }

            if (best != pivot)
            {
                for (var column = 0; column < size; column++)
                {
                    (working[pivot, column], working[best, column]) = (working[best, column], working[pivot, column]);
                }

                (solution[pivot], solution[best]) = (solution[best], solution[pivot]);
            }

            for (var row = pivot + 1; row < size; row++)
            {
                var factor = working[row, pivot] / working[pivot, pivot];
                if (factor == 0d)
                {
                    continue;
                }

                for (var column = pivot; column < size; column++)
                {
                    working[row, column] -= factor * working[pivot, column];
                }

                solution[row] -= factor * solution[pivot];
            }
        }

        var answer = new double[size];
        for (var row = size - 1; row >= 0; row--)
        {
            var sum = solution[row];
            for (var column = row + 1; column < size; column++)
            {
                sum -= working[row, column] * answer[column];
            }

            answer[row] = sum / working[row, row];
        }

        return answer;
    }

    private static string Fingerprint(
        IReadOnlyList<decimal> coefficients,
        IReadOnlyList<decimal> means,
        IReadOnlyList<decimal> scales,
        decimal intercept,
        decimal lambda,
        int rows)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"rows|{rows}|lambda|{lambda:0.####}|intercept|{intercept:0.######};");

        for (var index = 0; index < coefficients.Count; index++)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"f{index}|mean={means[index]:0.######}|scale={scales[index]:0.######}|beta={coefficients[index]:0.######};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
