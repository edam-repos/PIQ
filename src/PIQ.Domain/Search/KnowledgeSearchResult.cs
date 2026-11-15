namespace PIQ.Domain.Search;

/// <summary>
/// One ranked full-text match. <see cref="Rank"/> comes from PostgreSQL <c>ts_rank</c> over the weighted
/// search vector, and <see cref="Headline"/> is a body fragment with the matched terms highlighted.
/// </summary>
public sealed class KnowledgeSearchResult
{
    /// <summary>Document identity.</summary>
    public Guid Id { get; set; }

    /// <summary>Canonical opportunity the document belongs to, when known.</summary>
    public Guid? OpportunityId { get; set; }

    /// <summary>Document class.</summary>
    public SearchSourceType SourceType { get; set; }

    /// <summary>Headline or caption.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Publication instant (UTC).</summary>
    public DateTime PublishedAt { get; set; }

    /// <summary>Relevance score; higher is more relevant.</summary>
    public float Rank { get; set; }

    /// <summary>Body fragment with matched terms wrapped in HTML <c>mark</c> elements.</summary>
    public string Headline { get; set; } = string.Empty;
}
