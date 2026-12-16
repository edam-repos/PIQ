using PIQ.Domain.Connectors;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// One payload to ingest, and the opportunity it belongs to. An empty <see cref="OpportunityId"/> asks the
/// service to resolve the opportunity by the payload's symbol and create it when it does not exist.
/// </summary>
/// <param name="Response">Raw payload returned by a connector.</param>
/// <param name="OpportunityId">Target opportunity, or <see cref="Guid.Empty"/> to resolve by symbol.</param>
/// <param name="JobId">Scheduler job that requested the ingestion, recorded in provenance.</param>
public sealed record IngestionRequest(
    ProviderResponse Response,
    Guid OpportunityId = default,
    string? JobId = null);

/// <summary>
/// What one ingestion wrote. The counts are evidence, not decoration: they are the run's item counts in
/// the heartbeat row that makes "no data" distinguishable from "the collector never ran" (PIQ 07 §2).
/// </summary>
/// <param name="RunId">Heartbeat row identity for this ingestion run.</param>
/// <param name="OpportunityId">Opportunity the payload was attached to.</param>
/// <param name="CanonicalRowsInserted">Canonical rows created.</param>
/// <param name="CanonicalRowsUpdated">Canonical rows refreshed from the same natural key.</param>
/// <param name="FactsRecorded">Fingerprints recorded; zero on a replay of the same window.</param>
/// <param name="SearchDocumentsIndexed">Documents written to the PostgreSQL projection.</param>
/// <param name="CatalogPath">Catalog path of the preserved raw payload, when one was stored.</param>
/// <param name="Warnings">Facts the normalizer could not use, with reasons.</param>
public sealed record IngestionResult(
    Guid RunId,
    Guid OpportunityId,
    int CanonicalRowsInserted,
    int CanonicalRowsUpdated,
    int FactsRecorded,
    int SearchDocumentsIndexed,
    string? CatalogPath,
    IReadOnlyList<string> Warnings);

/// <summary>
/// What a rollback removed (<c>WAVE-6.21</c>, <c>WI-0348</c>): the trace the onboarding refusal carries, so a reader can see that
/// nothing of a failed first add remains.
/// </summary>
/// <param name="OpportunityRemoved">Whether the new opportunity row was removed.</param>
/// <param name="SearchDocumentsRemoved">Search-projection documents deleted with it.</param>
/// <param name="ArtifactsRemoved">Raw provider payloads purged from the content catalog.</param>
/// <param name="ArtifactBranchesRetained">Catalog branches the back end retained, when any.</param>
/// <param name="ArtifactProblem">Why the artifact purge failed, or <c>null</c> when it succeeded.</param>
public sealed record IngestionRollback(
    bool OpportunityRemoved,
    int SearchDocumentsRemoved,
    int ArtifactsRemoved,
    int ArtifactBranchesRetained,
    string? ArtifactProblem);

/// <summary>
/// The single write path from a provider payload to the three sinks: canonical rows in SQL Server,
/// searchable text in PostgreSQL, and the raw artifact in the content catalog. Everything that ingests
/// goes through here, so provenance and idempotency are enforced once (PIQ 07 §5).
/// </summary>
public interface ICanonicalIngestionService
{
    /// <summary>
    /// Normalizes a payload and writes it to all three sinks idempotently.
    /// </summary>
    /// <param name="request">Payload, target opportunity and originating job.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was written, with the run's item counts.</returns>
    Task<IngestionResult> IngestAsync(IngestionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards an opportunity that an onboarding request created and could not complete (<c>WAVE-6.20</c>): the platform's remove is
    /// archive (<c>DEC-146</c>), so this exists only to leave nothing of a first add that failed after its identity was written. It is
    /// never called for a symbol that was already tracked before the request.
    /// </summary>
    /// <param name="opportunityId">The newly created opportunity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was removed, or <c>null</c> when the opportunity was not there.</returns>
    Task<IngestionRollback?> DiscardNewOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}
