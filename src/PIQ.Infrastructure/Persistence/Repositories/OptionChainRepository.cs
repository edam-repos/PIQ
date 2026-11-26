using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IOptionChainRepository"/> (<c>WI-0038</c>). One indexed read per call: the
/// contracts recorded against the opportunity, ordered so the caller draws a surface without sorting. No pricing, no
/// Greek estimation and no interpolation happens here — the rows are the columns the ingestion path wrote.
/// </summary>
public sealed class OptionChainRepository : IOptionChainRepository
{
    /// <summary>
    /// Upper bound on a single chain, so a hostile or accidental request cannot make the host materialise an unbounded
    /// chain. A recorded equity chain is a few thousand rows at most.
    /// </summary>
    public const int MaximumChainSize = 5000;

    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public OptionChainRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<RecordedOptionChain?> ReadRecordedChainAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities
            .AsNoTracking()
            .Where(candidate => candidate.OpportunityId == opportunityId)
            .Select(candidate => candidate.Identity.Symbol)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var contracts = await _db.OptionContracts
            .AsNoTracking()
            .Where(contract => EF.Property<Guid>(contract, "OpportunityId") == opportunityId)
            .OrderBy(contract => contract.ExpirationDate)
            .ThenBy(contract => contract.Strike)
            .ThenBy(contract => contract.OptionType)
            .Take(MaximumChainSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new RecordedOptionChain(opportunityId, opportunity, contracts);
    }
}
