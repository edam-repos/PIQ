using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using PIQ.Domain.Connectors;

namespace PIQ.Client.Shared;

/// <summary>
/// One entry of the corporate and macro event timeline (<c>WI-0036</c> zone 5), presented as a reader needs it (<c>WAVE-3.49</c>,
/// <c>WI-0230</c>): a headline that says what happened, a sentence that says when and by whom, chips for the form and its items, an
/// impact line that says "not yet measured" instead of printing a placeholder, and the filing's identifiers in a details line rather
/// than in the sentence.
/// </summary>
/// <param name="OccurredAt">The instant the recorded row happened, which is the order the timeline is read in.</param>
/// <param name="Kind">Which recorded surface the entry came from.</param>
/// <param name="Title">The headline: what happened, in words.</param>
/// <param name="Detail">The sentence: when, by whom, and which items when the record carries them.</param>
/// <param name="Source">Provider or subsystem that recorded it, when the row names one.</param>
/// <param name="Chips">Short facts a reader scans: the form's meaning and the items it covers.</param>
/// <param name="Impact">What the record says about impact, or that none was measured.</param>
/// <param name="Details">Identifiers kept for traceability, shown under a disclosure.</param>
/// <param name="Link">A public address for the underlying record, when one can be built.</param>
/// <param name="DateOnly">Whether the record carries a date but no time, so the entry does not imply midnight.</param>
public sealed record PiqTimelineEntry(
    DateTime OccurredAt,
    string Kind,
    string Title,
    string Detail,
    string? Source,
    IReadOnlyList<string>? Chips = null,
    string? Impact = null,
    string? Details = null,
    string? Link = null,
    bool DateOnly = false);

/// <summary>
/// Builds the event timeline (<c>WI-0036</c> zone 5) from the three recorded surfaces that feed it, and turns each row into something a
/// reader can act on: a filing states the form's meaning and its items, a recalibration states what moved, a notification states its
/// severity and read state. Ordering stays deterministic (newest first, then kind, then title), so the timeline remains citable.
/// </summary>
/// <remarks>
/// Nothing is inferred from thin air: a field the record does not carry is absent from the entry, and an impact the platform never
/// measured is reported as not measured rather than as "Unclassified". The identifiers a filing carries are preserved in
/// <see cref="PiqTimelineEntry.Details"/> for traceability.
/// </remarks>
public static class PiqTimeline
{
    /// <summary>Kind label for a recorded event-metadata row.</summary>
    public const string EventMetadataKind = "Recorded event";

    /// <summary>Kind label for a recorded recalibration.</summary>
    public const string RecalibrationKind = "Score recalibration";

    /// <summary>Kind label for a recorded notification.</summary>
    public const string NotificationKind = "Notification";

    /// <summary>
    /// What an event row with an unreadable payload says. The platform kept the raw text rather than claiming to have understood it.
    /// </summary>
    public const string UnparsedPayloadDetail =
        "The recorded payload was not valid JSON. The platform kept the raw text and reports it as unparsed rather than " +
        "summarising a document it could not read.";

    /// <summary>What the timeline says when an impact exists in no recorded form.</summary>
    public const string ImpactNotMeasured = "Impact not yet measured.";

    private static readonly Regex FormFromTitle = new(
        @"^(?<form>[0-9A-Za-z.\- ]+?)\s+(?:—|filed\b)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FormFromSummary = new(
        @"filing\s+(?<form>[0-9A-Za-z.\-]+)\s*\(",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex AccessionFromSummary = new(
        @"accession\s+(?<value>[0-9\-]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex DocumentFromSummary = new(
        @"primary document\s+(?<value>[^\s;]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex FilingUrl = new(
        @"https?://\S+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex IsoDate = new(
        @"(?<value>\d{4}-\d{2}-\d{2})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex WrittenDate = new(
        @"\bon\s+(?<value>\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ItemNumber = new(
        @"\b(?<value>\d{1,2}\.\d{2})\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Merges the three recorded surfaces into one deterministic, newest-first timeline.</summary>
    /// <param name="events">Recorded event-metadata rows, or <c>null</c> when the read failed.</param>
    /// <param name="recalibrations">Recorded recalibrations, or <c>null</c> when the read failed.</param>
    /// <param name="notifications">Recorded notifications, or <c>null</c> when the read failed.</param>
    /// <param name="take">Maximum entries to return.</param>
    /// <param name="bars">Recorded bars, when the page holds them; they turn an event into a measured reaction (<c>WI-0232</c>).</param>
    /// <returns>The timeline entries, newest first; empty when nothing is recorded.</returns>
    public static IReadOnlyList<PiqTimelineEntry> Build(
        IReadOnlyList<RecordedEventMetadata>? events,
        IReadOnlyList<RecordedRecalibration>? recalibrations,
        IReadOnlyList<RecordedNotification>? notifications,
        int take = 40,
        IReadOnlyList<RecordedBar>? bars = null)
    {
        if (take <= 0)
        {
            return [];
        }

        var entries = new List<PiqTimelineEntry>();

        foreach (var recorded in events ?? [])
        {
            entries.Add(FromEvent(recorded, bars));
        }

        foreach (var recalibration in recalibrations ?? [])
        {
            entries.Add(new PiqTimelineEntry(
                recalibration.OccurredAt,
                RecalibrationKind,
                $"Score recalibration · {recalibration.Classification}",
                DetailOf(recalibration),
                recalibration.EventType,
                [$"magnitude {recalibration.Magnitude.ToString("0.#", CultureInfo.InvariantCulture)}"],
                "Recorded adjustment, not a fresh score."));
        }

        foreach (var notification in notifications ?? [])
        {
            entries.Add(new PiqTimelineEntry(
                notification.CreatedAt,
                NotificationKind,
                notification.Title,
                DetailOf(notification),
                notification.Severity,
                [notification.Severity, notification.IsRead ? "read" : "unread"]));
        }

        return PreferEnriched(entries)
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Kind, StringComparer.Ordinal)
            .ThenBy(entry => entry.Title, StringComparer.Ordinal)
            .Take(take)
            .ToArray();
    }

    private static PiqTimelineEntry FromEvent(RecordedEventMetadata recorded, IReadOnlyList<RecordedBar>? bars)
    {
        if (!recorded.PayloadParsed)
        {
            return new PiqTimelineEntry(
                recorded.EventTimestamp,
                EventMetadataKind,
                "Recorded event (unreadable payload)",
                UnparsedPayloadDetail,
                recorded.Source);
        }

        var summary = ReadString(recorded.Payload, "summary") ?? string.Empty;
        var title = ReadString(recorded.Payload, "title") ?? summary;
        var classification = ReadString(recorded.Payload, "impactClassification")
                             ?? ReadString(recorded.Payload, "classification");

        if (IsFiling(recorded, title, summary))
        {
            return FilingEntry(recorded, title, summary, classification, bars);
        }

        var impact = IsPlaceholder(classification)
            ? ImpactNotMeasured
            : $"Classified {classification}.";

        return new PiqTimelineEntry(
            recorded.EventTimestamp,
            EventMetadataKind,
            title,
            summary,
            recorded.Source,
            Impact: impact);
    }

    private static PiqTimelineEntry FilingEntry(
        RecordedEventMetadata recorded,
        string title,
        string summary,
        string? classification,
        IReadOnlyList<RecordedBar>? bars)
    {
        var form = ReadString(recorded.Payload, "form")
                   ?? Match(FormFromTitle, title)
                   ?? Match(FormFromSummary, summary);
        var formLabel = ReadString(recorded.Payload, "formLabel") ?? SecFilingVocabulary.FormLabel(form);

        var itemNumbers = SecFilingVocabulary.SplitItems(ReadString(recorded.Payload, "items"));

        if (itemNumbers.Count == 0)
        {
            itemNumbers = ItemNumber.Matches(summary)
                .Select(match => match.Groups["value"].Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        var filedOn = FiledOn(summary, title, recorded.EventTimestamp);
        var company = ReadString(recorded.Payload, "company") ?? CompanyFromSummary(summary);

        var headline = form is null
            ? "Filing recorded"
            : formLabel is null
                ? form
                : $"{form} — {formLabel}";

        // The sentence uses the form's plain name; the parenthetical ("material event") belongs to the headline, not to prose.
        var plainLabel = formLabel is null
            ? "filing"
            : formLabel.Split('(', StringSplitOptions.TrimEntries)[0].ToLowerInvariant();
        var article = plainLabel.Length > 0 && "aeiou".Contains(plainLabel[0], StringComparison.OrdinalIgnoreCase)
            ? "An"
            : "A";
        var filedDate = filedOn.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        var formSuffix = form is null ? string.Empty : $" ({form})";
        var sentence = company is not null
            ? $"{company} filed a {plainLabel}{formSuffix} on {filedDate}."
            : $"{article} {plainLabel}{formSuffix} was filed on {filedDate}.";

        var chips = new List<string>();

        if (formLabel is not null)
        {
            chips.Add(formLabel);
        }

        foreach (var item in itemNumbers)
        {
            chips.Add(SecFilingVocabulary.ItemLabel(item) is { } label ? $"{item} {label}" : item);
        }

        var details = new List<string>();
        var accession = ReadString(recorded.Payload, "accession") ?? Match(AccessionFromSummary, summary);
        var summaryUrl = FilingUrl.Match(summary) is { Success: true } found ? found.Value.TrimEnd('.') : null;
        var document = ReadString(recorded.Payload, "primaryDocument") ?? Match(DocumentFromSummary, summary);

        if (accession is not null)
        {
            details.Add($"accession {accession}");
        }

        if (!string.IsNullOrWhiteSpace(document))
        {
            details.Add($"document {document.TrimEnd('.')}");
        }

        if (itemNumbers.Count == 0)
        {
            details.Add("items were not recorded in this capture");
        }

        // WAVE-3.50 (WI-0232): a filing's impact is what the tape did — the first session after it and the volume it carried — when
        // the page holds the bars; otherwise the record's own classification, or the absence of one.
        var reaction = PiqEventReactions.TryCompute(recorded.EventTimestamp, bars);
        var impact = reaction is not null
            ? reaction.Describe()
            : IsPlaceholder(classification)
                ? ImpactNotMeasured
                : $"Classified {classification}.";

        return new PiqTimelineEntry(
            recorded.EventTimestamp,
            EventMetadataKind,
            headline,
            sentence,
            recorded.Source,
            chips,
            impact,
            details.Count == 0 ? null : string.Join(" · ", details),
            ReadString(recorded.Payload, "filingUrl") ?? summaryUrl,
            DateOnly: true);
    }

    /// <summary>
    /// Keeps one entry per recorded filing when a re-capture recorded the same filing twice (<c>WI-0231</c>): the same date and the same
    /// form is the same filing, and the richer row — the one that knows its items or its address — is the one a reader needs.
    /// </summary>
    private static IEnumerable<PiqTimelineEntry> PreferEnriched(IEnumerable<PiqTimelineEntry> entries)
    {
        var kept = new List<PiqTimelineEntry>();
        var byFiling = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var entry in entries)
        {
            var key = FilingKey(entry);

            if (key is null)
            {
                kept.Add(entry);
                continue;
            }

            if (byFiling.TryGetValue(key, out var existing))
            {
                if (Richness(entry) > Richness(kept[existing]))
                {
                    kept[existing] = entry;
                }

                continue;
            }

            byFiling[key] = kept.Count;
            kept.Add(entry);
        }

        return kept;
    }

    private static string? FilingKey(PiqTimelineEntry entry)
    {
        if (!string.Equals(entry.Kind, EventMetadataKind, StringComparison.Ordinal) || entry.Chips is null)
        {
            return null;
        }

        var form = entry.Title.Split(' ', 2)[0];

        return SecFilingVocabulary.IsKnownForm(form)
            ? $"{entry.OccurredAt:yyyy-MM-dd}|{form}"
            : null;
    }

    private static int Richness(PiqTimelineEntry entry) =>
        (entry.Chips?.Count ?? 0) + (entry.Link is null ? 0 : 1);

    private static bool IsFiling(RecordedEventMetadata recorded, string title, string summary) =>
        string.Equals(recorded.EventType, "Filing", StringComparison.OrdinalIgnoreCase)
        || string.Equals(ReadString(recorded.Payload, "eventType"), "Filing", StringComparison.OrdinalIgnoreCase)
        || FormFromTitle.IsMatch(title)
        || FormFromSummary.IsMatch(summary);

    private static bool IsPlaceholder(string? classification) =>
        string.IsNullOrWhiteSpace(classification)
        || string.Equals(classification, "Unclassified", StringComparison.OrdinalIgnoreCase);

    private static DateTime FiledOn(string summary, string title, DateTime fallback)
    {
        if (WrittenDate.Match(summary) is { Success: true } written &&
            DateTime.TryParseExact(
                written.Groups["value"].Value,
                ["d MMM yyyy", "d MMMM yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsedWritten))
        {
            return parsedWritten;
        }

        var iso = IsoDate.Match(summary) is { Success: true } fromSummary
            ? fromSummary.Groups["value"].Value
            : IsoDate.Match(title) is { Success: true } fromTitle
                ? fromTitle.Groups["value"].Value
                : null;

        return iso is not null && DateTime.TryParseExact(
            iso,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsedIso)
            ? parsedIso
            : fallback;
    }

    private static string? CompanyFromSummary(string summary)
    {
        var index = summary.IndexOf(" filed a ", StringComparison.OrdinalIgnoreCase);

        if (index > 0)
        {
            return summary[..index].Trim();
        }

        var filed = summary.IndexOf(" filed ", StringComparison.OrdinalIgnoreCase);

        return filed > 0 ? summary[..filed].Trim() : null;
    }

    private static string? Match(Regex pattern, string text)
    {
        var match = pattern.Match(text);

        if (!match.Success)
        {
            return null;
        }

        foreach (var group in new[] { "value", "form" })
        {
            if (match.Groups[group].Success && match.Groups[group].Value.Trim() is { Length: > 0 } captured)
            {
                return captured;
            }
        }

        return null;
    }

    private static string DetailOf(RecordedRecalibration recalibration) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"A recorded recalibration of {recalibration.Classification} at magnitude {recalibration.Magnitude:0.#} moved opportunity " +
            $"{recalibration.OpportunityAdjustment:+0.#;-0.#;0}, risk {recalibration.RiskAdjustment:+0.#;-0.#;0} and confidence " +
            $"{recalibration.ConfidenceAdjustment:+0.#;-0.#;0} points. The adjustments were written with the score, not recomputed here.");

    private static string DetailOf(RecordedNotification notification)
    {
        var readState = notification.IsRead
            ? notification.ReadAt is { } readAt
                ? $"read on {readAt.ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture)} UTC"
                : "marked read with no instant recorded"
            : "not yet read";

        return $"{notification.Message} ({notification.Severity}; {readState})";
    }

    /// <summary>
    /// Reads a named string out of a recorded payload. The payload is schema-less by design, so a missing or non-string field yields
    /// <c>null</c> and the caller falls back to the row's own classification.
    /// </summary>
    private static string? ReadString(JsonElement payload, string property)
    {
        if (payload.ValueKind != JsonValueKind.Object
            || !payload.TryGetProperty(property, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
