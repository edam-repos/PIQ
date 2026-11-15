using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// EF Core implementation of the <c>jsonb</c> event metadata store. Containment queries use the
/// PostgreSQL <c>@&gt;</c> operator so the GIN index on <c>Payload</c> applies.
/// </summary>
public sealed class PostgreSqlEventMetadataRepository : IEventMetadataRepository
{
    private const int MaximumResultLimit = 500;

    private readonly PostgreSqlDbContext _context;

    /// <summary>Creates the repository.</summary>
    /// <param name="context">PostgreSQL context.</param>
    public PostgreSqlEventMetadataRepository(PostgreSqlDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EventMetadataEntry>> FindAsync(
        EventMetadataQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var payload = string.IsNullOrWhiteSpace(query.PayloadContainsJson)
            ? "{}"
            : query.PayloadContainsJson;

        var limit = Math.Clamp(query.Limit, 1, MaximumResultLimit);

        // JSONB containment in SQL: the parameter is cast explicitly so the GIN index is eligible.
        var rows = _context.EventMetadata
            .FromSql($"SELECT * FROM event_metadata WHERE \"Payload\" @> {payload}::jsonb");

        if (!string.IsNullOrWhiteSpace(query.EventType))
        {
            var eventType = query.EventType;
            rows = rows.Where(entry => entry.EventType == eventType);
        }

        if (query.OpportunityId is { } opportunityId)
        {
            rows = rows.Where(entry => entry.OpportunityId == opportunityId);
        }

        return await rows
            .OrderByDescending(entry => entry.EventTimestamp)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> UpsertAsync(
        IReadOnlyCollection<EventMetadataEntry> entries,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (entries.Count == 0)
        {
            return 0;
        }

        var identifiers = entries.Select(entry => entry.Id).ToArray();

        var existing = await _context.EventMetadata
            .Where(entry => identifiers.Contains(entry.Id))
            .ToDictionaryAsync(entry => entry.Id, cancellationToken)
            .ConfigureAwait(false);

        foreach (var entry in entries)
        {
            if (existing.TryGetValue(entry.Id, out var stored))
            {
                stored.OpportunityId = entry.OpportunityId;
                stored.EventType = entry.EventType;
                stored.EventTimestamp = entry.EventTimestamp;
                stored.Source = entry.Source;
                stored.PayloadJson = entry.PayloadJson;
                continue;
            }

            _context.EventMetadata.Add(entry);
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return entries.Count;
    }
}
