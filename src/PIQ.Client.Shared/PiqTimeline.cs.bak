using System.Text.Json;

namespace PIQ.Client.Shared;

/// <summary>
/// One entry of the corporate and macro event timeline (<c>WI-0036</c> zone 5). It is a view of one recorded row —
/// an event metadata row, a recalibration or a notification — reduced to what a list can show without interpreting it.
/// </summary>
/// <param name="OccurredAt">The instant the recorded row happened, which is the order the timeline is read in.</param>
/// <param name="Kind">Which recorded surface the entry came from.</param>
/// <param name="Title">The row's own headline.</param>
/// <param name="Detail">What the row says, in its own words where it has any.</param>
/// <param name="Source">Provider or subsystem that recorded it, when the row names one.</param>
public sealed record PiqTimelineEntry(
    DateTime OccurredAt,
    string Kind,
    string Title,
    string Detail,
    string? Source);

/// <summary>
/// Builds the event timeline (<c>WI-0036</c> zone 5) from the three recorded surfaces that feed it. Ordering is a
/// recorded fact applied deterministically — newest first, then kind, then title — so the same recorded rows always
/// produce the same list, which is what makes the timeline citable (<c>WI-0093</c>'s lesson about unstable pages).
/// </summary>
/// <remarks>
/// Nothing is inferred: an event whose stored payload was not valid JSON says so instead of being summarised, a
/// recalibration shows the adjustment points the platform recorded, and a notification shows the severity and the
/// read state it carries. The client does not merge two rows into a new claim.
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
    /// What an event row with an unreadable payload says. The platform kept the raw text rather than claiming to have
    /// understood it, so the timeline repeats that rather than guessing at a headline.
    /// </summary>
    public const string UnparsedPayloadDetail =
        "The recorded payload was not valid JSON. The platform kept the raw text and reports it as unparsed rather than " +
        "summarising a document it could not read.";

    /// <summary>Merges the three recorded surfaces into one deterministic, newest-first timeline.</summary>
    /// <param name="events">Recorded event-metadata rows, or <c>null</c> when the read failed.</param>
    /// <param name="recalibrations">Recorded recalibrations, or <c>null</c> when the read failed.</param>
    /// <param name="notifications">Recorded notifications, or <c>null</c> when the read failed.</param>
    /// <param name="take">Maximum entries to return.</param>
    /// <returns>The timeline entries, newest first; empty when nothing is recorded.</returns>
    public static IReadOnlyList<PiqTimelineEntry> Build(
        IReadOnlyList<RecordedEventMetadata>? events,
        IReadOnlyList<RecordedRecalibration>? recalibrations,
        IReadOnlyList<RecordedNotification>? notifications,
        int take = 40)
    {
        if (take <= 0)
        {
            return [];
        }

        var entries = new List<PiqTimelineEntry>();

        foreach (var recorded in events ?? [])
        {
            entries.Add(new PiqTimelineEntry(
                recorded.EventTimestamp,
                EventMetadataKind,
                TitleOf(recorded),
                DetailOf(recorded),
                recorded.Source));
        }

        foreach (var recalibration in recalibrations ?? [])
        {
            entries.Add(new PiqTimelineEntry(
                recalibration.OccurredAt,
                RecalibrationKind,
                recalibration.EventTitle,
                DetailOf(recalibration),
                recalibration.EventType));
        }

        foreach (var notification in notifications ?? [])
        {
            entries.Add(new PiqTimelineEntry(
                notification.CreatedAt,
                NotificationKind,
                notification.Title,
                DetailOf(notification),
                notification.Severity));
        }

        return entries
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Kind, StringComparer.Ordinal)
            .ThenBy(entry => entry.Title, StringComparer.Ordinal)
            .Take(take)
            .ToArray();
    }

    private static string TitleOf(RecordedEventMetadata recorded) =>
        ReadString(recorded.Payload, "title")
        ?? ReadString(recorded.Payload, "summary")
        ?? recorded.EventType;

    private static string DetailOf(RecordedEventMetadata recorded)
    {
        if (!recorded.PayloadParsed)
        {
            return UnparsedPayloadDetail;
        }

        var summary = ReadString(recorded.Payload, "summary");
        var classification = ReadString(recorded.Payload, "impactClassification")
                             ?? ReadString(recorded.Payload, "classification");

        return (summary, classification) switch
        {
            (null, null) => $"{recorded.EventType} recorded by {recorded.Source}.",
            (not null, null) => summary!,
            (null, not null) => $"{recorded.EventType} classified {classification} by {recorded.Source}.",
            _ => $"{summary} Classified {classification}.",
        };
    }

    private static string DetailOf(RecordedRecalibration recalibration) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"Classified {recalibration.Classification} at magnitude {recalibration.Magnitude:0.#}. Recorded adjustments: opportunity {recalibration.OpportunityAdjustment:+0.#;-0.#;0}, risk {recalibration.RiskAdjustment:+0.#;-0.#;0}, confidence {recalibration.ConfidenceAdjustment:+0.#;-0.#;0}.");

    private static string DetailOf(RecordedNotification notification)
    {
        // Acknowledging records the instant; when a row says it was read but carries no instant, say exactly that rather
        // than formatting a null into an empty string.
        var readState = notification.IsRead
            ? notification.ReadAt is { } readAt
                ? $"read {readAt.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)} UTC"
                : "marked read with no instant recorded"
            : "not yet read";

        return $"{notification.Message} Severity {notification.Severity}; {readState}.";
    }

    /// <summary>
    /// Reads a named string out of a recorded payload. The payload is schema-less by design, so a missing or
    /// non-string field yields <c>null</c> and the caller falls back to the row's own classification instead of
    /// inventing a headline.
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
