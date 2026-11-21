using System.Globalization;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// What a caller submits to the Digital Investment Memory (<c>WI-0033</c>).
/// </summary>
/// <param name="Kind">What kind of memory this is.</param>
/// <param name="OpportunityId">Opportunity the memory is about, when the caller knows one.</param>
/// <param name="Symbol">Instrument the memory came from; required when no opportunity is named, so the record can still be found.</param>
/// <param name="Title">Headline of the memory.</param>
/// <param name="Narrative">What was learned or what happened.</param>
/// <param name="EvidenceFingerprints">Fingerprints of the recorded facts the narrative explains.</param>
/// <param name="OccurredAt">When the memory applies; defaults to the instant it is recorded.</param>
public sealed record MemoryRecordDraft(
    MemoryRecordKind Kind,
    Guid? OpportunityId,
    string? Symbol,
    string? Title,
    string? Narrative,
    IReadOnlyList<string>? EvidenceFingerprints = null,
    DateTime? OccurredAt = null);

/// <summary>What validating a <see cref="MemoryRecordDraft"/> produced.</summary>
/// <param name="IsValid">Whether the draft may be stored.</param>
/// <param name="Reason">Why it may not, written for the caller.</param>
/// <param name="Record">The record to store, when the draft is valid.</param>
public sealed record MemoryRecordValidation(bool IsValid, string Reason, MemoryRecord? Record)
{
    /// <summary>A refusal that states the rule the draft broke.</summary>
    /// <param name="reason">Why the draft may not be stored.</param>
    /// <returns>The validation result.</returns>
    public static MemoryRecordValidation Refused(string reason) => new(false, reason, null);

    /// <summary>An accepted draft and the record it becomes.</summary>
    /// <param name="record">The record to store.</param>
    /// <returns>The validation result.</returns>
    public static MemoryRecordValidation Accepted(MemoryRecord record) => new(true, string.Empty, record);
}

/// <summary>
/// The rules a memory record must satisfy before it is stored (<c>WI-0033</c>), as a pure function so the API, a job and a
/// test all refuse for the same reason.
/// </summary>
/// <remarks>
/// The rules are deliberately about <em>findability</em> and honesty rather than taste. A record with no title cannot be
/// found; a record with no narrative says nothing; a record that names neither an opportunity nor a symbol cannot be tied
/// to anything the platform holds; and a record dated in the future claims to be about something that has not happened
/// yet (<c>DEC-039</c> logic applied to a date: the clock is not evidence).
/// </remarks>
public static class MemoryRecordRules
{
    /// <summary>Longest title a memory record may carry.</summary>
    public const int TitleMaximumLength = 200;

    /// <summary>Longest narrative a memory record may carry; a post-mortem, not a filing.</summary>
    public const int NarrativeMaximumLength = 8000;

    /// <summary>Longest symbol a record may carry, matching the canonical identity column.</summary>
    public const int SymbolMaximumLength = 32;

    /// <summary>Most evidence fingerprints one record may cite.</summary>
    public const int EvidenceMaximumCount = 20;

    /// <summary>Validates and normalises a submission.</summary>
    /// <param name="draft">What the caller submitted.</param>
    /// <param name="author">Principal that submitted it; recorded so a lesson has an author.</param>
    /// <param name="recordedAt">Instant the platform is recording it, read from the platform clock.</param>
    /// <returns>The record to store, or the reason it may not be stored.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="draft"/> is null.</exception>
    public static MemoryRecordValidation Validate(
        MemoryRecordDraft draft,
        string author,
        DateTime recordedAt)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (!Enum.IsDefined(draft.Kind))
        {
            return MemoryRecordValidation.Refused(
                string.Create(CultureInfo.InvariantCulture, $"'{draft.Kind}' is not a kind of memory record the platform keeps."));
        }

        var title = (draft.Title ?? string.Empty).Trim();
        if (title.Length == 0)
        {
            return MemoryRecordValidation.Refused(
                "A memory record needs a title: it is the line a search result shows, and a record nobody can find is not memory.");
        }

        if (title.Length > TitleMaximumLength)
        {
            return MemoryRecordValidation.Refused(
                string.Create(CultureInfo.InvariantCulture, $"A title may be at most {TitleMaximumLength} characters; this one is {title.Length}."));
        }

        var narrative = (draft.Narrative ?? string.Empty).Trim();
        if (narrative.Length == 0)
        {
            return MemoryRecordValidation.Refused(
                "A memory record needs a narrative: what was learned, or what actually happened.");
        }

        if (narrative.Length > NarrativeMaximumLength)
        {
            return MemoryRecordValidation.Refused(
                string.Create(CultureInfo.InvariantCulture, $"A narrative may be at most {NarrativeMaximumLength} characters; this one is {narrative.Length}. Attach a document to the catalog for anything longer."));
        }

        var symbol = (draft.Symbol ?? string.Empty).Trim().ToUpperInvariant();
        if (symbol.Length > SymbolMaximumLength)
        {
            return MemoryRecordValidation.Refused(
                string.Create(CultureInfo.InvariantCulture, $"A symbol may be at most {SymbolMaximumLength} characters; '{symbol}' is not one."));
        }

        if (draft.OpportunityId is null && symbol.Length == 0)
        {
            return MemoryRecordValidation.Refused(
                "A memory record must name an opportunity or a symbol; a lesson attached to neither cannot be found again, and a lesson nobody can find is not learned.");
        }

        var evidence = (draft.EvidenceFingerprints ?? [])
            .Select(fingerprint => (fingerprint ?? string.Empty).Trim())
            .Where(fingerprint => fingerprint.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (evidence.Length > EvidenceMaximumCount)
        {
            return MemoryRecordValidation.Refused(
                string.Create(CultureInfo.InvariantCulture, $"A record may cite at most {EvidenceMaximumCount} evidence fingerprints; this one cites {evidence.Length}."));
        }

        var occurredAt = (draft.OccurredAt ?? recordedAt).ToUniversalTime();
        if (occurredAt > recordedAt.ToUniversalTime())
        {
            return MemoryRecordValidation.Refused(
                "A memory record cannot be dated after the instant it is recorded: a lesson about something that has not happened yet is a forecast, and the platform keeps no forecast here.");
        }

        var author_ = (author ?? string.Empty).Trim();

        return MemoryRecordValidation.Accepted(new MemoryRecord
        {
            MemoryRecordId = Guid.NewGuid(),
            Kind = draft.Kind,
            OpportunityId = draft.OpportunityId,
            Symbol = symbol,
            Title = title,
            Narrative = narrative,
            EvidenceFingerprintsJson = System.Text.Json.JsonSerializer.Serialize(evidence),
            Author = author_.Length == 0 ? "unattributed" : author_,
            OccurredAt = occurredAt,
            RecordedAt = recordedAt.ToUniversalTime(),
        });
    }
}
