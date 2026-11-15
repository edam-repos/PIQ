namespace PIQ.Domain.Search;

/// <summary>
/// A semi-structured event payload (guidance change, insider filing, macro print) stored as <c>jsonb</c>.
/// Schema-less by design (PIQ 02, "Search &amp; Metadata Engine").
/// </summary>
public sealed class EventMetadataEntry
{
    /// <summary>Event identity.</summary>
    public Guid Id { get; set; }

    /// <summary>Canonical opportunity the event belongs to, when known.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>Event classification, for example <c>GuidanceChange</c>.</summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>Instant the event occurred (UTC).</summary>
    public DateTime EventTimestamp { get; set; }

    /// <summary>Provider or subsystem that raised the event.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Event attributes as a JSON object literal. Stored as <c>jsonb</c>.</summary>
    public string PayloadJson { get; set; } = "{}";

    /// <summary>Insertion instant (UTC); assigned by the database when absent.</summary>
    public DateTime? CreatedAt { get; set; }
}
