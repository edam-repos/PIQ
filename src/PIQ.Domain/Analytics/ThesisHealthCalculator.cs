using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// What one health evaluation produced. The score is a fact derived from recorded evidence, never a narrated
/// number, and the fingerprint names the evidence it was derived from (DEC-026, <c>AGENTS.md</c> §2).
/// </summary>
/// <param name="IsAssessable">Whether any assumption existed to evaluate.</param>
/// <param name="Score">Health score 0-100; meaningless when <paramref name="IsAssessable"/> is <c>false</c>.</param>
/// <param name="AssumptionCount">Assumptions considered.</param>
/// <param name="ValidatedCount">Assumptions the evidence supports.</param>
/// <param name="ChallengedCount">Assumptions with mixed or incomplete evidence.</param>
/// <param name="ContradictedCount">Assumptions the evidence contradicts.</param>
/// <param name="UnverifiedCount">Assumptions no evidence has been evaluated against.</param>
/// <param name="RequiresHumanReview">Whether contradiction or a sub-threshold score demands a human decision.</param>
/// <param name="Rationale">Explanation produced alongside the number, by the same function.</param>
/// <param name="EvidenceFingerprint">Digest of the evidence the score was computed from.</param>
public sealed record ThesisHealthResult(
    bool IsAssessable,
    decimal Score,
    int AssumptionCount,
    int ValidatedCount,
    int ChallengedCount,
    int ContradictedCount,
    int UnverifiedCount,
    bool RequiresHumanReview,
    string Rationale,
    string EvidenceFingerprint);

/// <summary>
/// Computes <see cref="InvestmentThesis.ThesisHealthScore"/> from explicit assumptions (WI-0023). Each
/// assumption contributes its recorded confidence, weighted by what its validation status is worth:
/// validated evidence counts in full, an unverified assumption counts half, a challenged one a third, and a
/// contradiction contributes nothing. The score is the mean contribution, so contradicting evidence always
/// degrades it — the property the work item demands.
/// </summary>
/// <remarks>
/// A thesis with no assumptions is <em>not assessable</em> rather than healthy: PIQ's thesis model is a set of
/// explicit assumptions, so an empty one has no evidence to score, and inventing a number for it would be the
/// narration the platform forbids. The service that persists the result keeps the recorded score in that case
/// and records the assessment as not assessable.
/// </remarks>
public static class ThesisHealthCalculator
{
    /// <summary>Score below which the thesis is flagged for human review.</summary>
    public const decimal ReviewThreshold = 50m;

    private const decimal ValidatedWeight = 1.0m;
    private const decimal UnverifiedWeight = 0.5m;
    private const decimal ChallengedWeight = 0.3m;
    private const decimal ContradictedWeight = 0m;

    /// <summary>Computes the health score and its evidence fingerprint.</summary>
    /// <param name="assumptions">Assumptions recorded against the thesis.</param>
    /// <returns>The score, its breakdown, the review flag and the evidence it used.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="assumptions"/> is null.</exception>
    public static ThesisHealthResult Compute(IEnumerable<Assumption> assumptions)
    {
        ArgumentNullException.ThrowIfNull(assumptions);

        var ordered = assumptions
            .OrderBy(assumption => assumption.AssumptionId)
            .ThenBy(assumption => assumption.Statement, StringComparer.Ordinal)
            .ToArray();

        var validated = ordered.Count(assumption => Is(assumption, AssumptionValidationStatus.Validated));
        var challenged = ordered.Count(assumption => Is(assumption, AssumptionValidationStatus.Challenged));
        var contradicted = ordered.Count(assumption => Is(assumption, AssumptionValidationStatus.Contradicted));
        var unverified = ordered.Length - validated - challenged - contradicted;

        if (ordered.Length == 0)
        {
            return new ThesisHealthResult(
                IsAssessable: false,
                Score: 0m,
                AssumptionCount: 0,
                ValidatedCount: 0,
                ChallengedCount: 0,
                ContradictedCount: 0,
                UnverifiedCount: 0,
                RequiresHumanReview: false,
                Rationale: "No assumption is recorded, so there is no evidence to score. The recorded health score is kept.",
                EvidenceFingerprint: Fingerprint(Array.Empty<Assumption>()));
        }

        var total = 0m;
        foreach (var assumption in ordered)
        {
            total += Clamp(assumption.ConfidenceScore) * WeightFor(assumption.ValidationStatus);
        }

        var score = Math.Round(total / ordered.Length, 2, MidpointRounding.AwayFromZero);
        var requiresReview = contradicted > 0 || score < ReviewThreshold;
        var rationale = BuildRationale(ordered.Length, validated, challenged, contradicted, unverified, score);

        return new ThesisHealthResult(
            IsAssessable: true,
            Score: score,
            AssumptionCount: ordered.Length,
            ValidatedCount: validated,
            ChallengedCount: challenged,
            ContradictedCount: contradicted,
            UnverifiedCount: unverified,
            RequiresHumanReview: requiresReview,
            Rationale: rationale,
            EvidenceFingerprint: Fingerprint(ordered));
    }

    private static string BuildRationale(
        int total,
        int validated,
        int challenged,
        int contradicted,
        int unverified,
        decimal score)
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture,
            $"{total} assumption(s): {validated} validated, {challenged} challenged, {contradicted} contradicted, {unverified} unverified. ");
        builder.Append(CultureInfo.InvariantCulture, $"Weighted health score {score:0.##}.");

        if (contradicted > 0)
        {
            builder.Append(" Contradicted assumption(s) require human review.");
        }
        else if (score < ReviewThreshold)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $" Score is below the {ReviewThreshold:0.##} review threshold.");
        }

        return builder.ToString();
    }

    private static bool Is(Assumption assumption, string status) =>
        string.Equals(assumption.ValidationStatus, status, StringComparison.Ordinal);

    private static decimal WeightFor(string? validationStatus) => validationStatus switch
    {
        AssumptionValidationStatus.Validated => ValidatedWeight,
        AssumptionValidationStatus.Challenged => ChallengedWeight,
        AssumptionValidationStatus.Contradicted => ContradictedWeight,
        _ => UnverifiedWeight,
    };

    private static decimal Clamp(decimal confidence) => Math.Clamp(confidence, 0m, 100m);

    /// <summary>
    /// Digest of the evidence the score was computed from, so an assessment can be reproduced and a later
    /// contradiction shown to have changed the number rather than quietly replaced it.
    /// </summary>
    private static string Fingerprint(IReadOnlyList<Assumption> assumptions)
    {
        if (assumptions.Count == 0)
        {
            return Convert.ToHexStringLower(SHA256.HashData("thesis-health|empty"u8));
        }

        var builder = new StringBuilder();
        foreach (var assumption in assumptions)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{assumption.AssumptionId:N}|{assumption.ValidationStatus}|{assumption.ConfidenceScore:0.##};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
