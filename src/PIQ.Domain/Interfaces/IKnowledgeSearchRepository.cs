using PIQ.Domain.Search;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Write and query contract for the PostgreSQL full-text knowledge projection
/// (PIQ 02 "Search &amp; Metadata Engine", docs/project-specifications.md §4.2).
/// </summary>
public interface IKnowledgeSearchRepository
{
    /// <summary>
    /// Runs a ranked full-text search over indexed news, filings and transcripts.
    /// </summary>
    /// <param name="query">Search parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Matches ordered by relevance, each with a highlighted snippet.</returns>
    Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
        KnowledgeSearchQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts or updates documents in the search projection. The projection is derived data and can be
    /// rebuilt from the system of record at any time.
    /// </summary>
    /// <param name="documents">Documents to index.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of documents written.</returns>
    Task<int> IndexAsync(
        IReadOnlyCollection<KnowledgeSearchDocument> documents,
        CancellationToken cancellationToken = default);

    /// <summary>Counts the documents currently indexed for one opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>How many documents the projection holds for it.</returns>
    Task<int> CountByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Removes every indexed document belonging to an opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of documents removed.</returns>
    Task<int> DeleteByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}
