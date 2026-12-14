using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.MarketData;

/// <summary>One recorded ingestion run as the reconciliation read serves it (<c>WAVE-5.2</c>, <c>WI-0299</c>).</summary>
/// <param name="RunId">The run's identity.</param>
/// <param name="ProviderId">Provider that supplied the payload.</param>
/// <param name="Dataset">Dataset that was read.</param>
/// <param name="StartedAt">When the run started.</param>
/// <param name="CompletedAt">When it finished, or <c>null</c>.</param>
/// <param name="Outcome"><c>Succeeded</c>, <c>PartiallySucceeded</c> or <c>Failed</c>.</param>
/// <param name="RowsWritten">Canonical rows the run wrote.</param>
/// <param name="DocumentsWritten">Search documents it wrote.</param>
/// <param name="Detail">The shortfall or failure, or <c>null</c>.</param>
public sealed record IngestionRunModel(
    Guid RunId,
    string ProviderId,
    string Dataset,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string Outcome,
    int RowsWritten,
    int DocumentsWritten,
    string? Detail);

/// <summary>
/// The reconciliation read of one opportunity's ingestions (<c>WAVE-5.2</c>, <c>WI-0299</c>): what each run wrote to the two
/// stores, and what the search store holds now.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Runs">The most recent runs, newest first.</param>
/// <param name="ProjectedDocuments">How many documents the search store holds for it now.</param>
/// <param name="Note">What the read is, and what it is not.</param>
public sealed record IngestionHistoryRead(
    Guid OpportunityId,
    IReadOnlyList<IngestionRunModel> Runs,
    int ProjectedDocuments,
    string Note);

/// <summary>Reads an opportunity's ingestion runs (<c>WAVE-5.2</c>, <c>WI-0299</c>).</summary>
public interface IIngestionHistoryService
{
    /// <summary>Reads the recent runs and the current projection count.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">How many runs to serve, clamped to 1..50.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<IngestionHistoryRead?> GetAsync(Guid opportunityId, int take, CancellationToken cancellationToken = default);
}

/// <summary>
/// The two-store reconciliation (<c>WAVE-5.2</c>, <c>WI-0299</c>): each run records what it wrote to the canonical store and to
/// the search projection, and the read serves the projection's current count beside them. A run whose projection fell short is
/// <c>PartiallySucceeded</c> with the shortfall in its detail — the disagreement is visible instead of silent.
/// </summary>
public sealed class IngestionHistoryService : IIngestionHistoryService
{
    /// <summary>Most runs one read serves.</summary>
    public const int MaximumTake = 50;

    /// <summary>What the read is, and what it is not.</summary>
    public const string ReadNote =
        "Each run records what it wrote to the system of record and to the search projection; a run whose projection fell short " +
        "is PartiallySucceeded with the shortfall named, and the projection count is what the search store holds now. The " +
        "projection is derived and rebuildable, so a disagreement never loses a canonical fact.";

    private readonly SqlServerDbContext _db;
    private readonly IKnowledgeSearchRepository _search;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record, for the run rows.</param>
    /// <param name="search">The search projection, for its current count.</param>
    public IngestionHistoryService(SqlServerDbContext db, IKnowledgeSearchRepository search)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(search);

        _db = db;
        _search = search;
    }

    /// <inheritdoc />
    public async Task<IngestionHistoryRead?> GetAsync(
        Guid opportunityId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var exists = await _db.Opportunities
            .AsNoTracking()
            .AnyAsync(opportunity => opportunity.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            return null;
        }

        var size = Math.Clamp(take, 1, MaximumTake);

        var runs = await _db.ConnectorIngestionRuns
            .AsNoTracking()
            .Where(run => run.OpportunityId == opportunityId)
            .OrderByDescending(run => run.StartedAt)
            .Take(size)
            .Select(run => new IngestionRunModel(
                run.RunId,
                run.ProviderId,
                run.Dataset,
                run.StartedAt,
                run.CompletedAt,
                run.Outcome.ToString(),
                run.CanonicalRowsWritten,
                run.SearchDocumentsWritten,
                run.Detail))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var projected = await _search
            .CountByOpportunityAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        return new(opportunityId, runs, projected, ReadNote);
    }
}
