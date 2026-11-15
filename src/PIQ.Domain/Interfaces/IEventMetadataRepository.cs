using PIQ.Domain.Search;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Write and query contract for semi-structured event metadata stored as PostgreSQL <c>jsonb</c>
/// (PIQ 02, docs/project-specifications.md §4.2).
/// </summary>
public interface IEventMetadataRepository
{
    /// <summary>Finds events whose payload contains the supplied JSON object.</summary>
    /// <param name="query">Query parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Matching events, newest first.</returns>
    Task<IReadOnlyList<EventMetadataEntry>> FindAsync(
        EventMetadataQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates event metadata entries.</summary>
    /// <param name="entries">Entries to write.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of entries written.</returns>
    Task<int> UpsertAsync(
        IReadOnlyCollection<EventMetadataEntry> entries,
        CancellationToken cancellationToken = default);
}
