using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Scheduling;

/// <summary>
/// Monthly digital-memory maintenance: rebuild the PostgreSQL knowledge projection from the system of record
/// and prune provenance history past its retention window. The projection is derived data — losing it must
/// never lose knowledge — so rebuilding it is the maintenance job's core duty (PIQ 02, PIQ 07 §5.3).
/// </summary>
public sealed class MemoryMaintenanceJob
{
    private const int RetentionDays = 400;
    private const int NewsWindowDays = 180;
    private const int EventWindowDays = 365;

    private readonly SqlServerDbContext _db;
    private readonly IKnowledgeSearchRepository _search;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MemoryMaintenanceJob> _logger;

    /// <summary>Creates the job.</summary>
    /// <param name="db">Relational system of record.</param>
    /// <param name="search">PostgreSQL knowledge projection.</param>
    /// <param name="timeProvider">Clock for the retention cutoff.</param>
    /// <param name="logger">Logger for maintenance diagnostics.</param>
    public MemoryMaintenanceJob(
        SqlServerDbContext db,
        IKnowledgeSearchRepository search,
        TimeProvider timeProvider,
        ILogger<MemoryMaintenanceJob> logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _db = db;
        _search = search;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Runs the monthly maintenance pass.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the pass achieved.</returns>
    public async Task<IngestionBatchResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var cutoff = now.AddDays(-RetentionDays);

        var prunedRecords = await _db.ConnectorIngestionRecords
            .Where(record => record.RetrievedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        var prunedRuns = await _db.ConnectorIngestionRuns
            .Where(run => run.StartedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);

        // WAVE-3.21 (DEC-146): the projection follows the tracked set. An archived opportunity is not reindexed, so the
        // monthly pass does not rebuild documents for a ticker the platform has stopped tracking. The predicate is the
        // same one the ingestion reader uses.
        var opportunities = await _db.Opportunities
            .AsNoTracking()
            .Tracked()
            .Select(opportunity => new { opportunity.OpportunityId, opportunity.Identity.Symbol })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var newsSince = now.UtcDateTime.AddDays(-NewsWindowDays);
        var eventSince = now.UtcDateTime.AddDays(-EventWindowDays);
        var indexed = 0;

        foreach (var opportunity in opportunities)
        {
            var opportunityId = opportunity.OpportunityId;

            var news = await _db.NewsItems
                .AsNoTracking()
                .Where(item => EF.Property<Guid>(item, "OpportunityId") == opportunityId &&
                               item.PublishedDate >= newsSince)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var events = await _db.CorporateEvents
                .AsNoTracking()
                .Where(item => EF.Property<Guid>(item, "OpportunityId") == opportunityId &&
                               item.EventDate >= eventSince)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var documents = news
                .Select(item => new KnowledgeSearchDocument
                {
                    Id = DeterministicGuid.Create(
                        $"system-of-record|news|{opportunityId:N}|{item.PublishedDate:O}|{item.Headline}"),
                    OpportunityId = opportunityId,
                    SourceType = SearchSourceType.News,
                    Symbol = opportunity.Symbol,
                    Title = item.Headline,
                    Body = string.IsNullOrWhiteSpace(item.Summary) ? item.Headline : item.Summary,
                    Provider = "piq-system-of-record",
                    PublishedAt = item.PublishedDate,
                    MetadataJson = JsonSerializer.Serialize(new Dictionary<string, string>
                    {
                        ["sentiment"] = item.Sentiment,
                        ["category"] = item.Category,
                        ["rebuilt"] = "monthly-maintenance",
                    }),
                })
                .Concat(events.Select(item => new KnowledgeSearchDocument
                {
                    Id = DeterministicGuid.Create(
                        $"system-of-record|event|{opportunityId:N}|{item.EventDate:O}|{item.Title}"),
                    OpportunityId = opportunityId,
                    SourceType = SearchSourceType.Filing,
                    Symbol = opportunity.Symbol,
                    Title = item.Title,
                    Body = string.IsNullOrWhiteSpace(item.Summary) ? item.Title : item.Summary,
                    Provider = "piq-system-of-record",
                    PublishedAt = item.EventDate,
                    MetadataJson = JsonSerializer.Serialize(new Dictionary<string, string>
                    {
                        ["eventType"] = item.EventType,
                        ["impact"] = item.ImpactClassification,
                        ["rebuilt"] = "monthly-maintenance",
                    }),
                }))
                .ToArray();

            await _search.DeleteByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);
            indexed += await _search.IndexAsync(documents, cancellationToken).ConfigureAwait(false);
        }

        _logger.LogInformation(
            "Memory maintenance completed: {OpportunityCount} opportunities reindexed ({Indexed} documents), " +
            "{PrunedRecords} provenance rows and {PrunedRuns} heartbeat rows pruned past {RetentionDays} days",
            opportunities.Count,
            indexed,
            prunedRecords,
            prunedRuns,
            RetentionDays);

        return new IngestionBatchResult(opportunities.Count, prunedRecords + prunedRuns, indexed, []);
    }
}
