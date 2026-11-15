namespace PIQ.Domain.Content;

/// <summary>
/// The kinds of unstructured artifact the catalog holds (PIQ 02 "Content Catalog"): regulatory filings,
/// earnings call transcripts, research reports and anything else that is stored as bytes rather than as a
/// canonical relational row.
/// </summary>
public enum ContentArtifactCategory
{
    /// <summary>PDF or Office regulatory filing (10-K, 10-Q, 8-K, prospectus).</summary>
    Filing = 0,

    /// <summary>Earnings call or investor day transcript text.</summary>
    Transcript = 1,

    /// <summary>Broker, internal or third-party research report.</summary>
    ResearchReport = 2,

    /// <summary>Anything else that belongs to the opportunity dossier.</summary>
    Other = 3,
}
