namespace PIQ.Domain.Search;

/// <summary>Parameters for a ranked full-text search over the knowledge projection.</summary>
/// <param name="Query">Free-text query using web-search syntax (<c>"supply chain"</c>, <c>guidance -tariff</c>).</param>
/// <param name="Limit">Maximum number of ranked matches to return (1–200).</param>
/// <param name="SourceType">Optional restriction to one document class.</param>
/// <param name="OpportunityId">Optional restriction to one canonical opportunity.</param>
public sealed record KnowledgeSearchQuery(
    string Query,
    int Limit = 20,
    SearchSourceType? SourceType = null,
    Guid? OpportunityId = null);
