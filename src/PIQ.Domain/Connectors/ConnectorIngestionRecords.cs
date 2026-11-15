namespace PIQ.Domain.Connectors;

/// <summary>Outcome of one scheduled or on-demand collection run.</summary>
public enum IngestionOutcome
{
    /// <summary>Every item was collected and written.</summary>
    Succeeded = 0,

    /// <summary>Some items were written and some were rejected; the reasons are recorded.</summary>
    PartiallySucceeded = 1,

    /// <summary>Nothing was written.</summary>
    Failed = 2,
}

/// <summary>
/// Heartbeat row for one collection run: which provider and dataset ran, over which window, how many
/// items it produced and how it ended. A scheduled run may be late, but it may never be silently absent
/// (PIQ 07 §2), so this row is written even when the provider returned nothing.
/// </summary>
public class ConnectorIngestionRun
{
    /// <summary>Run identity.</summary>
    public Guid RunId { get; set; }

    /// <summary>Provider that was called.</summary>
    public string ProviderId { get; set; } = string.Empty;

    /// <summary>Dataset that was requested.</summary>
    public string Dataset { get; set; } = string.Empty;

    /// <summary>Category that was collected.</summary>
    public DataCategory Category { get; set; }

    /// <summary>Scheduler job that started the run, when applicable.</summary>
    public string? JobId { get; set; }

    /// <summary>Opportunity the run was attached to, when security-scoped.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>Instant the run started.</summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>Instant the run finished.</summary>
    public DateTimeOffset CompletedAt { get; set; }

    /// <summary>Items the provider returned.</summary>
    public int ItemCount { get; set; }

    /// <summary>Canonical rows written.</summary>
    public int CanonicalRowsWritten { get; set; }

    /// <summary>Search documents written.</summary>
    public int SearchDocumentsWritten { get; set; }

    /// <summary>How the run ended.</summary>
    public IngestionOutcome Outcome { get; set; }

    /// <summary>Failure or partial-success detail; <c>null</c> when the run succeeded cleanly.</summary>
    public string? Detail { get; set; }
}

/// <summary>
/// Fact-level provenance: one row per canonical fact a provider delivered, keyed by a deterministic
/// fingerprint. It is what makes re-delivery harmless (the fingerprint already exists) and a correction
/// visible (a new row against the same canonical key).
/// </summary>
public class ConnectorIngestionRecord
{
    /// <summary>Record identity.</summary>
    public Guid RecordId { get; set; }

    /// <summary>Run that wrote the record.</summary>
    public Guid RunId { get; set; }

    /// <summary>Provider that supplied the fact.</summary>
    public string ProviderId { get; set; } = string.Empty;

    /// <summary>Feed within the provider.</summary>
    public string Feed { get; set; } = string.Empty;

    /// <summary>Terms version under which the fact was collected.</summary>
    public string TermsVersion { get; set; } = string.Empty;

    /// <summary>Category of the fact.</summary>
    public DataCategory Category { get; set; }

    /// <summary>Canonical entity type, for example <c>TradeBar</c>.</summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>Deterministic fingerprint: provider + entity type + natural key + effective date.</summary>
    public string Fingerprint { get; set; } = string.Empty;

    /// <summary>Natural key of the canonical fact, for example <c>AAPL|2026-11-13</c>.</summary>
    public string NaturalKey { get; set; } = string.Empty;

    /// <summary>Date the fact is effective for.</summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>Instant the payload was retrieved.</summary>
    public DateTimeOffset RetrievedAt { get; set; }

    /// <summary>Opportunity the fact belongs to.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Catalog path of the raw payload this fact was derived from, when one was stored.</summary>
    public string? CatalogPath { get; set; }
}
