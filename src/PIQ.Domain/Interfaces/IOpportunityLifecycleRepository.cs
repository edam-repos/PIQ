namespace PIQ.Domain.Interfaces;

/// <summary>
/// Where an opportunity stands after an archive or restore call (<c>WAVE-3.21</c>, <c>DEC-146</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="ArchivedAt">When it was archived; <c>null</c> when it is tracked.</param>
/// <param name="ArchivedBy">The principal that archived it; <c>null</c> when it is tracked.</param>
/// <param name="Changed">Whether this call wrote the row, or found it already in that state.</param>
public sealed record OpportunityArchiveRecord(
    Guid OpportunityId,
    string Symbol,
    DateTimeOffset? ArchivedAt,
    string? ArchivedBy,
    bool Changed)
{
    /// <summary>Whether the opportunity is archived.</summary>
    public bool IsArchived => ArchivedAt is not null;
}

/// <summary>
/// The opportunity lifecycle write contract (<c>WAVE-3.21</c>, <c>DEC-146</c>): archive and restore, and nothing else.
/// <para>
/// It is deliberately separate from <see cref="IOpportunityRepository"/>: that contract is read-only by design, and
/// widening it to carry a lifecycle mutation would hand every reader a write. It is also not a create path — ingestion
/// remains the single hand that mints an identity.
/// </para>
/// </summary>
public interface IOpportunityLifecycleRepository
{
    /// <summary>
    /// Archives an opportunity: sets <c>ArchivedAt</c> and <c>ArchivedBy</c>. A row already archived is returned unchanged
    /// (<see cref="OpportunityArchiveRecord.Changed"/> is <c>false</c>), which is what makes a repeated call harmless.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="archivedAt">Instant of the archive, from the platform clock.</param>
    /// <param name="archivedBy">Principal the archive is attributed to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored state, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityArchiveRecord?> ArchiveAsync(
        Guid opportunityId,
        DateTimeOffset archivedAt,
        string archivedBy,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores an archived opportunity: clears <c>ArchivedAt</c> and <c>ArchivedBy</c>. A row already tracked is returned
    /// unchanged (<see cref="OpportunityArchiveRecord.Changed"/> is <c>false</c>).
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored state, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityArchiveRecord?> RestoreAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
