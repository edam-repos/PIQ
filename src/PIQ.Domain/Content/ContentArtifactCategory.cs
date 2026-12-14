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

    /// <summary>
    /// The raw payload a provider returned, kept for provenance and replay (<c>WAVE-5.2</c>, <c>WI-0300</c>). It is a
    /// <b>payload</b>, not a document: the chart, news and company-facts JSON the connectors returned, filed under their own
    /// category so a second archive consumer can find them by what they are and a filing stays a filing.
    /// </summary>
    ProviderPayload = 4,
}
