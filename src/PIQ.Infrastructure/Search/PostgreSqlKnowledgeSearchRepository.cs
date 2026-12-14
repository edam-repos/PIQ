using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// EF Core implementation of the PostgreSQL full-text knowledge projection. Searches are executed through
/// <c>piq_search_documents</c> so ranking (<c>ts_rank</c>) and highlighting (<c>ts_headline</c>) happen in
/// the database, next to the GIN index.
/// </summary>
public sealed class PostgreSqlKnowledgeSearchRepository : IKnowledgeSearchRepository
{
    private const int MaximumResultLimit = 200;

    private readonly PostgreSqlDbContext _context;

    /// <summary>Creates the repository.</summary>
    /// <param name="context">PostgreSQL context.</param>
    public PostgreSqlKnowledgeSearchRepository(PostgreSqlDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KnowledgeSearchResult>> SearchAsync(
        KnowledgeSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.Query))
        {
            return [];
        }

        var limit = Math.Clamp(query.Limit, 1, MaximumResultLimit);
        var sourceType = query.SourceType?.ToString();

        // Explicit casts keep PostgreSQL from inferring the wrong parameter type for NULL filters.
        var rows = await _context.Database
            .SqlQuery<KnowledgeSearchRow>(
                $"""
                 SELECT * FROM piq_search_documents(
                     {query.Query},
                     {limit},
                     CAST({sourceType} AS varchar),
                     CAST({query.OpportunityId} AS uuid))
                 """)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.Select(row => row.ToResult()).ToArray();
    }

    /// <inheritdoc />
    public async Task<int> IndexAsync(
        IReadOnlyCollection<KnowledgeSearchDocument> documents,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documents);

        if (documents.Count == 0)
        {
            return 0;
        }

        var identifiers = documents.Select(document => document.Id).ToArray();

        var existing = await _context.KnowledgeSearch
            .Where(document => identifiers.Contains(document.Id))
            .ToDictionaryAsync(document => document.Id, cancellationToken)
            .ConfigureAwait(false);

        foreach (var document in documents)
        {
            if (existing.TryGetValue(document.Id, out var stored))
            {
                stored.OpportunityId = document.OpportunityId;
                stored.SourceType = document.SourceType;
                stored.Symbol = document.Symbol;
                stored.Title = document.Title;
                stored.Body = document.Body;
                stored.Provider = document.Provider;
                stored.SourceUri = document.SourceUri;
                stored.PublishedAt = document.PublishedAt;
                stored.MetadataJson = document.MetadataJson;
                continue;
            }

            _context.KnowledgeSearch.Add(document);
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return documents.Count;
    }

    /// <inheritdoc />
    public Task<int> CountByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        return _context.KnowledgeSearch
            .Where(document => document.OpportunityId == opportunityId)
            .CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> DeleteByOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        return _context.KnowledgeSearch
            .Where(document => document.OpportunityId == opportunityId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Shape of a row returned by <c>piq_search_documents</c>.</summary>
    private sealed class KnowledgeSearchRow
    {
        public Guid Id { get; set; }

        public Guid? OpportunityId { get; set; }

        public string SourceType { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public DateTime PublishedAt { get; set; }

        public float Rank { get; set; }

        public string Headline { get; set; } = string.Empty;

        public KnowledgeSearchResult ToResult() => new()
        {
            Id = Id,
            OpportunityId = OpportunityId,
            SourceType = Enum.TryParse<SearchSourceType>(SourceType, ignoreCase: true, out var parsed)
                ? parsed
                : SearchSourceType.News,
            Title = Title,
            PublishedAt = PublishedAt,
            Rank = Rank,
            Headline = Headline,
        };
    }
}
