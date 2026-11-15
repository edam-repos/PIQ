namespace PIQ.Domain.Models;

/// <summary>
/// The vocabulary the thesis framework stores as text (PIQ 05, Domain 11). Values are the platform's
/// words, not free text: an assumption carries one of <see cref="AssumptionValidationStatus"/>, a risk one
/// of <see cref="RiskSeverity"/>, a catalyst one of <see cref="CatalystImpact"/>. Keeping them here means a
/// typo is a rejected request rather than a silent, unqueryable value.
/// </summary>
public static class AssumptionValidationStatus
{
    /// <summary>No evidence has been evaluated against the assumption yet.</summary>
    public const string Unverified = "Unverified";

    /// <summary>Recorded evidence supports the assumption.</summary>
    public const string Validated = "Validated";

    /// <summary>Evidence is mixed or incomplete; the assumption is still open.</summary>
    public const string Challenged = "Challenged";

    /// <summary>Recorded evidence contradicts the assumption.</summary>
    public const string Contradicted = "Contradicted";

    /// <summary>Every value the platform accepts.</summary>
    public static IReadOnlyList<string> All { get; } =
        [Unverified, Validated, Challenged, Contradicted];

    /// <summary>Answers whether a value belongs to the vocabulary.</summary>
    /// <param name="value">Candidate value.</param>
    /// <returns><c>true</c> when the value is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);
}

/// <summary>Severity vocabulary for a thesis risk factor (PIQ 05, Domain 11).</summary>
public static class RiskSeverity
{
    /// <summary>Unlikely to affect the thesis.</summary>
    public const string Low = "Low";

    /// <summary>Worth monitoring.</summary>
    public const string Moderate = "Moderate";

    /// <summary>Could invalidate part of the thesis.</summary>
    public const string High = "High";

    /// <summary>Would invalidate the thesis.</summary>
    public const string Severe = "Severe";

    /// <summary>Every value the platform accepts.</summary>
    public static IReadOnlyList<string> All { get; } = [Low, Moderate, High, Severe];

    /// <summary>Answers whether a value belongs to the vocabulary.</summary>
    /// <param name="value">Candidate value.</param>
    /// <returns><c>true</c> when the value is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);
}

/// <summary>Expected-impact vocabulary for a thesis catalyst (PIQ 05, Domain 11).</summary>
public static class CatalystImpact
{
    /// <summary>Meaningfully strengthens the thesis.</summary>
    public const string StrongPositive = "Strong Positive";

    /// <summary>Supports the thesis.</summary>
    public const string Positive = "Positive";

    /// <summary>Neither supports nor undermines it.</summary>
    public const string Neutral = "Neutral";

    /// <summary>Works against the thesis.</summary>
    public const string Negative = "Negative";

    /// <summary>Materially undermines the thesis.</summary>
    public const string StrongNegative = "Strong Negative";

    /// <summary>Every value the platform accepts.</summary>
    public static IReadOnlyList<string> All { get; } =
        [StrongPositive, Positive, Neutral, Negative, StrongNegative];

    /// <summary>Answers whether a value belongs to the vocabulary.</summary>
    /// <param name="value">Candidate value.</param>
    /// <returns><c>true</c> when the value is one of <see cref="All"/>.</returns>
    public static bool IsKnown(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);
}
