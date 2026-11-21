using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The rules a submitted expectation has to satisfy before it is recorded (WI-0081). They are a pure function of the
/// request and the rows already on file, so the API, the service and its tests cannot disagree about what a valid
/// submission is.
/// </summary>
/// <remarks>
/// The one rule with a consequence beyond validation is the duplicate rule. The governance analysis centres its
/// scenarios on the <em>mean</em> of the recorded expectations, so recording the same expectation twice would move the
/// anchor without anyone changing their mind. A submission that matches an unresolved row is therefore answered with
/// that row instead of a second copy; a submission that matches a row whose outcome is already recorded is a new
/// cycle, and is recorded.
/// </remarks>
public static class ExpectationSubmissionRules
{
    /// <summary>Longest expectation category the column and the read model carry.</summary>
    public const int MaximumTypeLength = 64;

    /// <summary>Status a newly recorded expectation carries: recorded, not yet realised.</summary>
    public const string OpenStatus = "Open";

    /// <summary>
    /// Normalises a submitted category: trimmed, because a trailing space would make two spellings of the same measure
    /// two different measures to every downstream comparison.
    /// </summary>
    /// <param name="expectationType">Category as submitted.</param>
    /// <returns>The category as it would be recorded; empty when nothing was submitted.</returns>
    public static string NormalizeType(string? expectationType) => expectationType?.Trim() ?? string.Empty;

    /// <summary>
    /// Answers whether a normalised category can be recorded.
    /// </summary>
    /// <param name="normalizedType">Category after <see cref="NormalizeType"/>.</param>
    /// <returns>A reason the submission cannot be recorded, or <c>null</c> when it can.</returns>
    public static string? ValidateType(string normalizedType)
    {
        ArgumentNullException.ThrowIfNull(normalizedType);

        if (normalizedType.Length == 0)
        {
            return "An expectation must name the measure it is about, for example 'Revenue' or 'PriceTarget'.";
        }

        return normalizedType.Length <= MaximumTypeLength
            ? null
            : $"An expectation category may be at most {MaximumTypeLength} characters.";
    }

    /// <summary>
    /// Finds the unresolved recorded expectation a submission repeats, if there is one. The comparison is ordinal and
    /// case-insensitive on the category and exact on the value: the same measure at the same number is the same
    /// expectation, and recording it twice would move the anchor.
    /// </summary>
    /// <param name="recorded">Expectations already on file for the opportunity.</param>
    /// <param name="normalizedType">Category after <see cref="NormalizeType"/>.</param>
    /// <param name="expectedValue">Value submitted.</param>
    /// <returns>The row the submission repeats, or <c>null</c> when it is a new expectation.</returns>
    public static ExpectationRecord? FindRepeatedUnresolved(
        IEnumerable<ExpectationRecord> recorded,
        string normalizedType,
        decimal expectedValue)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        ArgumentNullException.ThrowIfNull(normalizedType);

        return recorded.FirstOrDefault(row =>
            !ExpectationGovernanceCalculator.IsResolved(row)
            && row.ExpectedValue == expectedValue
            && string.Equals(row.ExpectationType, normalizedType, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Builds the row a validated submission records: the normalised category, the value, no outcome yet, and the
    /// instant the person recorded it.
    /// </summary>
    /// <param name="normalizedType">Category after <see cref="NormalizeType"/>.</param>
    /// <param name="expectedValue">Value submitted.</param>
    /// <param name="recordedAt">Instant the expectation was recorded (UTC).</param>
    /// <returns>The row to persist.</returns>
    public static ExpectationRecord CreateRecord(string normalizedType, decimal expectedValue, DateTime recordedAt)
    {
        ArgumentNullException.ThrowIfNull(normalizedType);

        return new ExpectationRecord
        {
            CreatedDate = recordedAt,
            ExpectationType = normalizedType,
            ExpectedValue = expectedValue,
            ActualValue = 0m,
            Variance = 0m,
            Status = OpenStatus,
        };
    }

    /// <summary>Status of an expectation whose realised value came in above what was expected.</summary>
    public const string ExceededStatus = "Exceeded";

    /// <summary>Status of an expectation whose realised value came in below what was expected.</summary>
    public const string MissedStatus = "Missed";

    /// <summary>Status of an expectation whose realised value matched what was expected.</summary>
    public const string RealizedStatus = "Realized";

    /// <summary>
    /// Records an outcome on an expectation: the realised value, the variance it implies and the status that says which
    /// way it went. The status names the <em>direction of the value</em>, not whether the outcome was good — an
    /// expectation about a cost that came in above plan is <see cref="ExceededStatus"/> and bad news, and the variance
    /// carries the sign a reader needs. Judging the outcome is the thesis's job, not this rule's.
    /// </summary>
    /// <param name="record">Recorded expectation to resolve.</param>
    /// <param name="actualValue">Value that was actually realised.</param>
    /// <returns>The same record, resolved.</returns>
    public static ExpectationRecord ApplyOutcome(ExpectationRecord record, decimal actualValue)
    {
        ArgumentNullException.ThrowIfNull(record);

        record.ActualValue = actualValue;
        record.Variance = actualValue - record.ExpectedValue;
        record.Status = actualValue > record.ExpectedValue
            ? ExceededStatus
            : actualValue < record.ExpectedValue
                ? MissedStatus
                : RealizedStatus;

        return record;
    }
}