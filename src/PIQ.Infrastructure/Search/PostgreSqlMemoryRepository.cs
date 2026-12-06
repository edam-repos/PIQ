using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// EF Core implementation of the Digital Investment Memory repository (<c>WI-0033</c>): it writes the records that have no
/// home in the system of record and searches them together with the indexed facts through the PostgreSQL
/// <c>piq_search_memory</c> function, so both halves are ranked by one <c>tsvector</c> query (<c>DEC-045</c>).
/// </summary>
/// <remarks>
/// A search returns identifiers and projections, never copies of facts: the caller loads the live row from the store that
/// owns it. The repository therefore has no "read the whole history" method — that question is answered by loading each
/// fact by identity, which is what keeps the memory from becoming a second source of truth.
/// </remarks>
public sealed class PostgreSqlMemoryRepository : IMemoryRepository
{
    private const int MaximumResultLimit = 200;

    private readonly PostgreSqlDbContext _context;

    /// <summary>Creates the repository.</summary>
    /// <param name="context">PostgreSQL context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    public PostgreSqlMemoryRepository(PostgreSqlDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _context = context;
    }

    /// <inheritdoc />
    public async Task<MemoryRecord> AddAsync(MemoryRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        _context.MemoryRecords.Add(record);

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return record;
    }

    /// <inheritdoc />
    public async Task<MemoryRecord?> FindAsync(Guid memoryRecordId, CancellationToken cancellationToken = default) =>
        await _context.MemoryRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(record => record.MemoryRecordId == memoryRecordId, cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<int> DeleteByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        var records = await _context.MemoryRecords
            .Where(record => record.OpportunityId == opportunityId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (records.Count == 0)
        {
            return 0;
        }

        _context.MemoryRecords.RemoveRange(records);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return records.Count;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MemorySearchResult>> SearchAsync(
        MemorySearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var text = (query.Query ?? string.Empty).Trim();

        if (text.Length == 0)
        {
            return [];
        }

        var limit = Math.Clamp(query.Take, 1, MaximumResultLimit);
        var opportunityId = query.OpportunityId ?? Guid.Empty;
        var kind = query.Kind is { } value ? value.ToString() : string.Empty;

        // The sentinel values keep the call free of null parameters: the function treats Guid.Empty and an empty kind as
        // "no restriction", which is the same convention the documents search uses. The identifier is aliased because the
        // row type must not carry a bare "Id": a domain projection is not a canonical entity with a surrogate key (DEC-006).
        var rows = await _context.Database
            .SqlQuery<MemorySearchRow>($"""
                SELECT "Id" AS "ReferenceId", "Source", "Title", "Snippet", "Rank", "OpportunityId", "OccurredAt"
                FROM piq_search_memory({text}, {limit}, {opportunityId}, {kind})
                """)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows
            .Select(row => new MemorySearchResult(
                row.ReferenceId,
                string.Equals(row.Source, nameof(MemorySourceKind.MemoryRecord), StringComparison.Ordinal)
                    ? MemorySourceKind.MemoryRecord
                    : MemorySourceKind.IndexedDocument,
                row.Title,
                row.Snippet,
                row.Rank,
                row.OpportunityId,
                row.OccurredAt))
            .ToArray();
    }

    /// <summary>Row shape the <c>piq_search_memory</c> function returns; never an entity, never tracked.</summary>
    private sealed class MemorySearchRow
    {
        public Guid ReferenceId { get; set; }

        public string Source { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Snippet { get; set; } = string.Empty;

        public float Rank { get; set; }

        public Guid? OpportunityId { get; set; }

        public DateTime OccurredAt { get; set; }
    }
}

