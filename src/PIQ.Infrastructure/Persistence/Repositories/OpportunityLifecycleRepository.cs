using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IOpportunityLifecycleRepository"/> (<c>WAVE-3.21</c>, <c>DEC-146</c>): the
/// archive and restore writes. It loads the tracked aggregate, so the decision (already archived? already tracked?) and
/// the write happen in one unit of work rather than across a read and a blind update.
/// </summary>
public sealed class OpportunityLifecycleRepository : IOpportunityLifecycleRepository
{
    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public OpportunityLifecycleRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<OpportunityArchiveRecord?> ArchiveAsync(
        Guid opportunityId,
        DateTimeOffset archivedAt,
        string archivedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archivedBy);

        var opportunity = await FindAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        if (opportunity.ArchivedAt is not null)
        {
            return Record(opportunity, changed: false);
        }

        opportunity.ArchivedAt = archivedAt;
        opportunity.ArchivedBy = Bounded(archivedBy);

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Record(opportunity, changed: true);
    }

    /// <inheritdoc />
    public async Task<OpportunityArchiveRecord?> RestoreAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await FindAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        if (opportunity.ArchivedAt is null)
        {
            return Record(opportunity, changed: false);
        }

        opportunity.ArchivedAt = null;
        opportunity.ArchivedBy = null;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Record(opportunity, changed: true);
    }

    private Task<OpportunityItem?> FindAsync(Guid opportunityId, CancellationToken cancellationToken) =>
        _db.Opportunities.FirstOrDefaultAsync(
            opportunity => opportunity.OpportunityId == opportunityId,
            cancellationToken);

    private static OpportunityArchiveRecord Record(OpportunityItem opportunity, bool changed) =>
        new(
            opportunity.OpportunityId,
            opportunity.Identity.Symbol,
            opportunity.ArchivedAt,
            opportunity.ArchivedBy,
            changed);

    private static string Bounded(string actor)
    {
        var trimmed = actor.Trim();

        return trimmed.Length <= OpportunityItem.ArchivedByMaximumLength
            ? trimmed
            : trimmed[..OpportunityItem.ArchivedByMaximumLength];
    }
}
