using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IOpportunityRepository"/> (WI-0019): the read and query side of the
/// canonical aggregate. Every read is untracked — a query is not a unit of work, and tracking a page of
/// aggregates would make the context's cost grow with the page size for no benefit.
/// </summary>
public sealed class OpportunityRepository : IOpportunityRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public OpportunityRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<OpportunityItem?> FindByIdAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Opportunities
            .AsNoTracking()
            .Include(opportunity => opportunity.Thesis)
            .FirstOrDefaultAsync(opportunity => opportunity.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OpportunityItem?> FindBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);

        var normalized = Normalize(symbol);

        return await _db.Opportunities
            .AsNoTracking()
            .Include(opportunity => opportunity.Thesis)
            .FirstOrDefaultAsync(opportunity => opportunity.Identity.Symbol == normalized, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<OpportunityItem>> QueryAsync(
        OpportunityQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var normalized = filter.Normalized();

        return await Apply(normalized)
            .OrderBy(opportunity => opportunity.Identity.Symbol)
            .Skip(normalized.Skip)
            .Take(normalized.Take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(
        OpportunityQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        return await Apply(filter.Normalized())
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<MarketStatistics?> GetMarketStatisticsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        // The snapshot has a shadow foreign key and no navigation on the aggregate (the trap WAVE-1.2 recorded),
        // so it is reached through EF.Property rather than a path the model does not expose.
        return await _db.MarketStatistics
            .AsNoTracking()
            .FirstOrDefaultAsync(
                statistics => EF.Property<Guid>(statistics, "OpportunityId") == opportunityId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private IQueryable<OpportunityItem> Apply(OpportunityQueryFilter filter)
    {
        var query = _db.Opportunities
            .AsNoTracking()
            .Include(opportunity => opportunity.Thesis)
            .AsQueryable();

        // WAVE-3.21 (DEC-146): the archive filter lives here, in the one place QueryAsync and CountAsync share, so a
        // page and its total cannot disagree about what "the tracked list" contains. Reads by id and by symbol are
        // deliberately not filtered: an archived ticker stays readable, and onboarding needs to find it to restore it.
        if (!filter.IncludeArchived)
        {
            query = query.Where(opportunity => opportunity.ArchivedAt == null);
        }

        // WAVE-4.13 (WI-0265): a row that is not a usable security is not listed — the same predicate every read uses,
        // asked here so a page and its total cannot disagree about what the list contains. The gates pass IncludeHidden.
        if (!filter.IncludeHidden)
        {
            query = query.Where(OpportunityVisibility.Visible);
        }

        // WAVE-4.16 (WI-0272): a group narrows the page to the tickers it holds, in the same predicate the count uses.
        if (filter.GroupId is { } groupId)
        {
            query = query.Where(opportunity => _db.TickerGroupMembers
                .Any(member => member.GroupId == groupId && member.OpportunityId == opportunity.OpportunityId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Symbol))
        {
            var symbol = Normalize(filter.Symbol);
            query = query.Where(opportunity => opportunity.Identity.Symbol == symbol);
        }

        if (!string.IsNullOrWhiteSpace(filter.Sector))
        {
            var sector = filter.Sector.Trim();
            query = query.Where(opportunity => opportunity.Identity.Sector == sector);
        }

        if (!string.IsNullOrWhiteSpace(filter.Industry))
        {
            var industry = filter.Industry.Trim();
            query = query.Where(opportunity => opportunity.Identity.Industry == industry);
        }

        // WAVE-4.16-Refinement (WI-0285, DEC-180): the picker's search. It matches the symbol or the company name, so a
        // reader who remembers "Microsoft" finds MSFT and a reader who remembers "MSFT" finds it too. It is applied here,
        // in the one predicate the page and its total share, and after the archive and visibility filters, so a search can
        // never surface a row the reader may not see.
        if (filter.Search is { Length: > 0 } search)
        {
            query = query.Where(opportunity =>
                opportunity.Identity.Symbol.Contains(search) ||
                opportunity.Identity.CompanyName.Contains(search));
        }

        return query;
    }

    private static string Normalize(string symbol) => symbol.Trim().ToUpperInvariant();
}

