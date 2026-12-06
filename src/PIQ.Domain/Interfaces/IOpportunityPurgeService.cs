namespace PIQ.Domain.Interfaces;

/// <summary>What a purge did, or why it did nothing (<c>WAVE-3.37</c>, <c>WI-0196</c>, <c>DEC-153</c>).</summary>
public enum OpportunityPurgeOutcome
{
    /// <summary>The ticker and its dependent rows were destroyed.</summary>
    Purged = 0,

    /// <summary>No opportunity holds that identifier.</summary>
    NotFound = 1,

    /// <summary>The typed confirmation did not match the ticker, so nothing was destroyed.</summary>
    ConfirmationMismatch = 2,
}

/// <summary>
/// What one purge destroyed (<c>DEC-153</c>): the ticker, the search documents and catalog artifacts removed, and whether the
/// relational aggregate was deleted. A caller can tell a refusal from an erasure by <see cref="Outcome"/> alone.
/// </summary>
/// <param name="Outcome">Whether the purge happened, and why not.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the purge named, when it could be read.</param>
/// <param name="Confirmation">The confirmation the caller typed.</param>
/// <param name="DocumentsDeleted">PostgreSQL documents removed.</param>
/// <param name="CatalogArtifactsPurged">Content-catalog artifacts removed.</param>
/// <param name="MemoryRecordsDeleted">Digital-memory records removed (<c>WI-0072</c>).</param>
public sealed record OpportunityPurgeResult(
    OpportunityPurgeOutcome Outcome,
    Guid OpportunityId,
    string? Symbol,
    string? Confirmation,
    int DocumentsDeleted,
    int CatalogArtifactsPurged,
    int MemoryRecordsDeleted)
{
    /// <summary>Whether the record was destroyed.</summary>
    public bool Purged => Outcome == OpportunityPurgeOutcome.Purged;
}

/// <summary>
/// The administrator's erasure act (<c>WI-0196</c>, <c>DEC-153</c>): removes a tracked ticker and everything the platform recorded
/// about it — the relational aggregate (cascaded), the PostgreSQL projection and the content-catalog payloads — after the caller
/// types the ticker as its confirmation. It is not archive (<c>DEC-146</c>): nothing is restorable afterwards.
/// </summary>
public interface IOpportunityPurgeService
{
    /// <summary>Purges one ticker when the confirmation names it.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="confirmation">The ticker the caller typed.</param>
    /// <param name="actor">Principal recorded in the audit statement.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was destroyed, or why nothing was.</returns>
    Task<OpportunityPurgeResult> PurgeAsync(
        Guid opportunityId,
        string? confirmation,
        string actor,
        CancellationToken cancellationToken = default);
}
