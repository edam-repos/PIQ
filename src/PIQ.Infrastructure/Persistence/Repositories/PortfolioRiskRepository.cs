using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IPortfolioRiskRepository"/> (<c>WI-0132</c>, <c>WI-0133</c>): one indexed read
/// over the canonical opportunity identities a cohort names. It resolves the recorded ticker and sector and adds nothing;
/// an id the table does not hold is absent from the result rather than returned with placeholders.
/// </summary>
public sealed class PortfolioRiskRepository : IPortfolioRiskRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public PortfolioRiskRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecordedCohortMember>> ReadCohortAsync(
        IReadOnlyCollection<Guid> opportunityIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        if (opportunityIds.Count == 0)
        {
            return [];
        }

        var ids = opportunityIds.Distinct().ToArray();

        var rows = await _db.Opportunities
            .AsNoTracking()
            .Where(candidate => ids.Contains(candidate.OpportunityId))
            .Select(candidate => new
            {
                candidate.OpportunityId,
                Symbol = candidate.Identity.Symbol,
                Sector = candidate.Identity.Sector,
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows
            .Select(row => new RecordedCohortMember(row.OpportunityId, row.Symbol, row.Sector))
            .OrderBy(member => member.Symbol, StringComparer.Ordinal)
            .ToArray();
    }
}
