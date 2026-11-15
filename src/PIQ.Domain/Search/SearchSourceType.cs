namespace PIQ.Domain.Search;

/// <summary>
/// The kinds of documents the search engine indexes (PIQ 05 Domains 13 and 16). The value is persisted
/// as text and constrained by <c>ck_knowledge_search_source_type</c>.
/// </summary>
public enum SearchSourceType
{
    /// <summary>News article or press release.</summary>
    News = 0,

    /// <summary>Regulatory filing, such as an SEC 10-K, 10-Q or 8-K.</summary>
    Filing = 1,

    /// <summary>Earnings call or investor-day transcript.</summary>
    Transcript = 2,
}
