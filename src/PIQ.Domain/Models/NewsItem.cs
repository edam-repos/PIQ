namespace PIQ.Domain.Models;

/// <summary>
/// News intelligence record with sentiment and category classification
/// (PIQ 05, Domain 13 - News Intelligence). Text is indexed for full-text search in the
/// Digital Investment Memory.
/// </summary>
public class NewsItem
{
    /// <summary>Date the article was published.</summary>
    public DateTime PublishedDate { get; set; }

    /// <summary>Publisher or feed that supplied the item.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Headline of the article.</summary>
    public string Headline { get; set; } = string.Empty;

    /// <summary>Summary or extracted article text.</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Sentiment classification (Positive, Neutral, Negative).</summary>
    public string Sentiment { get; set; } = string.Empty;

    /// <summary>Category used for routing and retrieval (Earnings, Macro, Industry, ...).</summary>
    public string Category { get; set; } = string.Empty;
}
