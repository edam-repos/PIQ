using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the event timeline the dashboard's zone 5 renders (<c>WI-0036</c>): the three recorded surfaces merge into one
/// deterministic newest-first list, an unreadable payload is reported as unreadable rather than summarised, and an
/// empty record produces an empty timeline instead of a filler row.
/// </summary>
public sealed class PiqTimelineTests
{
    private static readonly DateTime Anchor = new(2026, 11, 20, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheThreeRecordedSurfacesMergeIntoOneNewestFirstTimeline()
    {
        var events = new[] { Event(Anchor.AddHours(-6), "CorporateEvent", "Filing recorded", parsed: true) };
        var recalibrations = new[] { Recalibration(Anchor.AddHours(-3), "Score recalibration") };
        var notifications = new[] { Notification(Anchor.AddHours(-1), "Notification") };

        var entries = PiqTimeline.Build(events, recalibrations, notifications);

        Assert.Equal(3, entries.Count);
        Assert.Equal(PiqTimeline.NotificationKind, entries[0].Kind);
        Assert.Equal(PiqTimeline.RecalibrationKind, entries[1].Kind);
        Assert.Equal(PiqTimeline.EventMetadataKind, entries[2].Kind);
        Assert.True(entries[0].OccurredAt > entries[1].OccurredAt);
        Assert.True(entries[1].OccurredAt > entries[2].OccurredAt);
    }

    [Fact]
    public void AnUnparsedPayloadIsReportedAsUnparsedRatherThanSummarised()
    {
        var eventRow = Event(Anchor, "CorporateEvent", "headline the platform could not read", parsed: false);

        var entry = Assert.Single(PiqTimeline.Build([eventRow], null, null));

        Assert.Equal(PiqTimeline.UnparsedPayloadDetail, entry.Detail);
        Assert.Equal("Recorded event (unreadable payload)", entry.Title);
        Assert.Equal("sec-edgar", entry.Source);
    }

    [Fact]
    public void AParsedPayloadContributesItsOwnHeadlineAndSummary()
    {
        var payload = JsonDocument.Parse("""{ "title": "10-K filed", "summary": "Annual report accepted.", "impactClassification": "Neutral" }""");

        var eventRow = Event(Anchor, "CorporateEvent", "ignored", parsed: true) with { Payload = payload.RootElement };

        var entry = Assert.Single(PiqTimeline.Build([eventRow], null, null));

        // WAVE-3.49: the entry is composed for a reader; the classification is its own line, not a sentence tail.
        Assert.Equal("10-K — Annual report", entry.Title);
        Assert.Equal("Classified Neutral.", entry.Impact);
        Assert.Contains("was filed on", entry.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void RowsRecordedAtTheSameInstantAreOrderedTheSameWayEveryTime()
    {
        var events = new[] { Event(Anchor, "CorporateEvent", "B event", parsed: true) };
        var notifications = new[] { Notification(Anchor, "A notification") };

        var first = PiqTimeline.Build(events, null, notifications);
        var second = PiqTimeline.Build(events, null, notifications);

        Assert.Equal(
            first.Select(entry => entry.Title).ToArray(),
            second.Select(entry => entry.Title).ToArray());

        // Same instant: kind decides, and "Notification" sorts before "Recorded event" ordinally.
        Assert.Equal("A notification", first[0].Title);
        Assert.Equal("B event", first[1].Title);
    }

    [Fact]
    public void TheTakeLimitKeepsTheNewestEntries()
    {
        var notifications = Enumerable.Range(0, 5)
            .Select(index => Notification(Anchor.AddHours(-index), $"Notification {index}"))
            .ToArray();

        var entries = PiqTimeline.Build(null, null, notifications, take: 2);

        Assert.Equal(2, entries.Count);
        Assert.Equal("Notification 0", entries[0].Title);
        Assert.Equal("Notification 1", entries[1].Title);
    }

    [Fact]
    public void NothingRecordedMeansAnEmptyTimeline()
    {
        Assert.Empty(PiqTimeline.Build(null, null, null));
        Assert.Empty(PiqTimeline.Build([], [], []));
        Assert.Empty(PiqTimeline.Build(null, null, null, take: 0));
    }

    [Fact]
    public void ARecalibrationCarriesTheAdjustmentsThePlatformRecorded()
    {
        var entry = Assert.Single(PiqTimeline.Build(null, [Recalibration(Anchor, "Recalibration")], null));

        Assert.Contains("A recorded recalibration of Negative at magnitude 62.5", entry.Detail, StringComparison.Ordinal);
        Assert.Contains("opportunity -4", entry.Detail, StringComparison.Ordinal);
        Assert.Contains("risk +6", entry.Detail, StringComparison.Ordinal);
        Assert.Contains("confidence -2", entry.Detail, StringComparison.Ordinal);
    }

    private static RecordedEventMetadata Event(DateTime occurredAt, string eventType, string title, bool parsed)
    {
        var payload = parsed
            ? JsonDocument.Parse($$"""{ "title": "{{title}}" }""").RootElement
            : JsonDocument.Parse("\"raw text the reader could not parse\"").RootElement;

        return new RecordedEventMetadata(
            Guid.NewGuid(),
            Guid.NewGuid(),
            eventType,
            occurredAt,
            "sec-edgar",
            payload,
            parsed,
            occurredAt);
    }

    private static RecordedRecalibration Recalibration(DateTime occurredAt, string title) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        "CorporateEvent",
        title,
        "Negative",
        62.5m,
        RequiresNotification: true,
        OpportunityAdjustment: -4m,
        RiskAdjustment: 6m,
        ConfidenceAdjustment: -2m,
        ImpactedAssumptionIds: [],
        AssessmentId: Guid.NewGuid(),
        Rationale: "A materially negative filing.",
        OccurredAt: occurredAt);

    private static RecordedNotification Notification(DateTime createdAt, string title) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        null,
        title,
        "A materially negative event moved this opportunity's scores.",
        "Critical",
        IsRead: false,
        CreatedAt: createdAt,
        ReadAt: null);
}
