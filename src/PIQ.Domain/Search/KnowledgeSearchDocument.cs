namespace PIQ.Domain.Search;

/// <summary>
/// A searchable document projection (news, filing or transcript) stored in the PostgreSQL search database.
/// This is <b>derived, re-buildable</b> data: the authoritative fact lives in the SQL Server system of
/// record, so a loss of this index never loses platform knowledge.
/// </summary>
public sealed class KnowledgeSearchDocument
{
    /// <summary>Document identity.</summary>
    public Guid Id { get; set; }

    /// <summary>Canonical opportunity this document belongs to, when known.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>Document class.</summary>
    public SearchSourceType SourceType { get; set; }

    /// <summary>Security symbol the document relates to, when applicable.</summary>
    public string? Symbol { get; set; }

    /// <summary>Headline or filing caption; weighted highest in the search vector.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Full text body used for phrase search and snippet highlighting.</summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>Provider that supplied the document, for provenance.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Original document location, used to re-fetch the source.</summary>
    public string? SourceUri { get; set; }

    /// <summary>Publication instant (UTC).</summary>
    public DateTime PublishedAt { get; set; }

    /// <summary>
    /// Provider-specific attributes as a JSON object literal (for example
    /// <c>{"sentiment":"positive","confidence":0.82}</c>). Stored as <c>jsonb</c> and never as a fact.
    /// </summary>
    public string MetadataJson { get; set; } = "{}";

    /// <summary>Indexing instant (UTC); assigned by the database when absent.</summary>
    public DateTime? CreatedAt { get; set; }
}
