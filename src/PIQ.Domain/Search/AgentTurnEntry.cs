namespace PIQ.Domain.Search;

/// <summary>
/// One recorded agent turn as the search store keeps it (<c>WAVE-6.2</c>, <c>WI-0033</c>): the audit row the engine writes, durable
/// across restarts, so the drawer and the execute route read the same fact after a deploy.
/// </summary>
/// <remarks>
/// <para>
/// <b>A row, not a document.</b> The turn is read back by its correlation and ordered by the instant it started, so the columns are
/// typed rather than a JSONB blob: a fact the platform queries by identity is not semi-structured. The JSONB precedent
/// (<c>EventMetadataEntry</c>) is for payloads whose shape is the provider's.
/// </para>
/// <para>
/// <b>Derived where it must be.</b> The fingerprints are the record's own digests; nothing here is recomputed on read, so a turn read
/// back a year later says exactly what it said when it ran.
/// </para>
/// </remarks>
public sealed class AgentTurnEntry
{
    /// <summary>Identity of the turn (primary key).</summary>
    public Guid TurnId { get; set; }

    /// <summary>Conversation the turn belongs to.</summary>
    public Guid CorrelationId { get; set; }

    /// <summary>Role that ran the turn.</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Role that raised the request.</summary>
    public string Sender { get; set; } = string.Empty;

    /// <summary>Model client that answered, or the configured one when nothing answered.</summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>How the turn ended: <c>Completed</c>, <c>Failed</c>, <c>Refused</c> or <c>Cancelled</c>.</summary>
    public string Outcome { get; set; } = string.Empty;

    /// <summary>Why the turn ended as it did.</summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>The explanation the turn produced, or empty when it produced none.</summary>
    public string AnswerText { get; set; } = string.Empty;

    /// <summary>Digest of the ask.</summary>
    public string RequestFingerprint { get; set; } = string.Empty;

    /// <summary>Digest of the answer; empty when there was none.</summary>
    public string ResponseFingerprint { get; set; } = string.Empty;

    /// <summary>Digest of the recorded fact the answer explains; empty when none.</summary>
    public string EvidenceFingerprint { get; set; } = string.Empty;

    /// <summary>Opportunity the turn was about, when it was about one.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>When the turn started.</summary>
    public DateTimeOffset StartedAtUtc { get; set; }

    /// <summary>How long it took, in milliseconds.</summary>
    public double DurationMilliseconds { get; set; }
}
