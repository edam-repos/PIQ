using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>Parameters for a Digital Investment Memory search (<c>WI-0033</c>).</summary>
/// <param name="Query">Free-text query in web-search syntax, run through PostgreSQL <c>tsvector</c>.</param>
/// <param name="Take">Maximum hits to return (1–200).</param>
/// <param name="OpportunityId">Optional restriction to one opportunity.</param>
/// <param name="Kind">Optional restriction to one kind of memory record; indexed documents are then excluded, because a document is not a memory kind.</param>
public sealed record MemorySearchQuery(
    string Query,
    int Take = 20,
    Guid? OpportunityId = null,
    MemoryRecordKind? Kind = null);

/// <summary>
/// The Digital Investment Memory repository (<c>WI-0033</c>): it stores what has no home in the system of record and
/// searches both that and the indexed facts, through PostgreSQL <c>tsvector</c> (<c>DEC-045</c>).
/// </summary>
/// <remarks>
/// The two halves are deliberately different. <see cref="AddAsync"/> writes a post-mortem, a lesson or an outcome narrative
/// — rows only this store holds. <see cref="SearchAsync"/> reads across those rows <em>and</em> the indexed documents,
/// returning identifiers rather than copies, so a caller loads the live fact by identity and the memory never becomes a
/// second source of truth.
/// </remarks>
public interface IMemoryRepository
{
    /// <summary>Stores a memory record.</summary>
    /// <param name="record">The validated record to store.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored record.</returns>
    Task<MemoryRecord> AddAsync(MemoryRecord record, CancellationToken cancellationToken = default);

    /// <summary>Reads one memory record by identity.</summary>
    /// <param name="memoryRecordId">Record to read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The record, or <c>null</c> when it does not exist.</returns>
    Task<MemoryRecord?> FindAsync(Guid memoryRecordId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every memory record attached to an opportunity (<c>WI-0072</c>, <c>DEC-162</c>): the purge needs the memory projection
    /// to disappear with the record it remembers, or an erasure leaves summaries behind.
    /// </summary>
    /// <param name="opportunityId">Opportunity whose memory records are removed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of records removed.</returns>
    Task<int> DeleteByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Searches memory records and indexed facts through the <c>tsvector</c> ranking.</summary>
    /// <param name="query">Search parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Ranked hits, best match first.</returns>
    Task<IReadOnlyList<MemorySearchResult>> SearchAsync(
        MemorySearchQuery query,
        CancellationToken cancellationToken = default);
}
