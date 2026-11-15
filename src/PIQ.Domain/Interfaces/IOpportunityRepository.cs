using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read and write contract over the canonical opportunity aggregate (WI-0019). The aggregate is the unit of
/// consistency: it is loaded whole where it is needed and never assembled from parts by a caller. Queries are
/// SQL Server only — PostgreSQL is reached through <see cref="IKnowledgeSearchRepository"/>, because it holds a
/// derived projection, not the system of record (DEC-029).
/// </summary>
/// <remarks>
/// This contract does not create opportunities. Ingestion is the single write path for a new canonical row
/// (<c>CanonicalIngestionService</c>, PIQ 07 §5); duplicating that here would give the platform two ways to
/// mint an identity and no way to tell which one a row came from.
/// </remarks>
public interface IOpportunityRepository
{
    /// <summary>Loads one opportunity with its thesis, or <c>null</c> when it does not exist.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The aggregate, read without change tracking.</returns>
    Task<OpportunityItem?> FindByIdAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Loads one opportunity by its authoritative ticker symbol.</summary>
    /// <param name="symbol">Ticker symbol; matched case-insensitively.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The aggregate, read without change tracking, or <c>null</c>.</returns>
    Task<OpportunityItem?> FindBySymbolAsync(string symbol, CancellationToken cancellationToken = default);

    /// <summary>Queries opportunities by ticker, sector and industry.</summary>
    /// <param name="filter">Composable filter and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Matching aggregates ordered by symbol.</returns>
    Task<IReadOnlyList<OpportunityItem>> QueryAsync(
        OpportunityQueryFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>Counts the opportunities a filter matches, so a caller can page without guessing.</summary>
    /// <param name="filter">Composable filter; paging is ignored.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of matching opportunities.</returns>
    Task<int> CountAsync(OpportunityQueryFilter filter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the market snapshot for an opportunity. The snapshot is a one-to-one table with a shadow foreign
    /// key and no navigation on the aggregate, so it is read as its own fact.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The snapshot, or <c>null</c> when none was collected.</returns>
    Task<MarketStatistics?> GetMarketStatisticsAsync(Guid opportunityId, CancellationToken cancellationToken = default);
}
