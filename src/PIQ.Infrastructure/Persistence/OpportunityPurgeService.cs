using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Persistence;

/// <summary>
/// Purges one ticker across the three stores (<c>WI-0196</c>, <c>DEC-153</c>): PostgreSQL documents first, then the content catalog,
/// then the relational aggregate — whose twenty cascade configurations remove the children — so a failure leaves the record readable
/// rather than half-erased. The act is audited with one statement naming the actor, the ticker and what was destroyed.
/// </summary>
public sealed class OpportunityPurgeService : IOpportunityPurgeService
{
    private readonly SqlServerDbContext _db;
    private readonly IKnowledgeSearchRepository _search;
    private readonly IMemoryRepository _memory;
    private readonly IContentCatalog _catalog;
    private readonly ILogger<OpportunityPurgeService> _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="db">Relational system of record.</param>
    /// <param name="search">PostgreSQL projection.</param>
    /// <param name="memory">Digital-memory records attached to the opportunity (WI-0072).</param>
    /// <param name="catalog">Unstructured content catalog.</param>
    /// <param name="logger">Logger for the audit statement.</param>
    public OpportunityPurgeService(
        SqlServerDbContext db,
        IKnowledgeSearchRepository search,
        IMemoryRepository memory,
        IContentCatalog catalog,
        ILogger<OpportunityPurgeService> logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(logger);

        _db = db;
        _search = search;
        _memory = memory;
        _catalog = catalog;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<OpportunityPurgeResult> PurgeAsync(
        Guid opportunityId,
        string? confirmation,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _db.Opportunities
            .SingleOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return new OpportunityPurgeResult(OpportunityPurgeOutcome.NotFound, opportunityId, null, confirmation, 0, 0, 0);
        }

        var symbol = opportunity.Identity.Symbol;

        // The confirmation is the ticker typed by hand: a mismatch destroys nothing, so a wrong click cannot erase a record.
        if (!string.Equals(confirmation?.Trim(), symbol, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "Purge of {Symbol} ({OpportunityId}) refused: the confirmation '{Confirmation}' does not name the ticker",
                symbol,
                opportunityId,
                confirmation);

            return new OpportunityPurgeResult(
                OpportunityPurgeOutcome.ConfirmationMismatch,
                opportunityId,
                symbol,
                confirmation,
                0,
                0,
                0);
        }

        // The projections go first: a later failure leaves the record readable instead of half-erased (DEC-153 point 3).
        var documents = await _search.DeleteByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        var memoryRecords = await _memory.DeleteByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);
        var catalog = await _catalog.PurgeAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        _db.Opportunities.Remove(opportunity);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogWarning(
            "PURGE: {Actor} destroyed ticker {Symbol} ({OpportunityId}) — {Documents} search documents, {MemoryRecords} memory records, {Artifacts} catalog artifacts, and the relational aggregate by cascade (WI-0196, DEC-153, WI-0072)",
            actor,
            symbol,
            opportunityId,
            documents,
            memoryRecords,
            catalog.PayloadsDeleted);

        return new OpportunityPurgeResult(
            OpportunityPurgeOutcome.Purged,
            opportunityId,
            symbol,
            confirmation,
            documents,
            catalog.PayloadsDeleted,
            memoryRecords);
    }
}
