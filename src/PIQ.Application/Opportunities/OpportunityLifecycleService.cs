using PIQ.Domain.Interfaces;

namespace PIQ.Application.Opportunities;

/// <summary>What one archive or restore call did (<c>WAVE-3.21</c>, <c>DEC-146</c>).</summary>
public enum OpportunityArchiveChange
{
    /// <summary>The ticker was archived by this call: it left the list and stopped being polled.</summary>
    Archived,

    /// <summary>The ticker was already archived; nothing was written.</summary>
    AlreadyArchived,

    /// <summary>The ticker was restored by this call: it is back in the list and polled again.</summary>
    Restored,

    /// <summary>The ticker was already tracked; nothing was written.</summary>
    AlreadyTracked,
}

/// <summary>The state of one opportunity after an archive or restore call (<c>DEC-146</c>).</summary>
/// <param name="Change">What the call did, or found already done.</param>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Authoritative ticker symbol.</param>
/// <param name="ArchivedAt">When it was archived; <c>null</c> when it is tracked.</param>
/// <param name="ArchivedBy">The principal that archived it; <c>null</c> when it is tracked.</param>
public sealed record OpportunityArchiveState(
    OpportunityArchiveChange Change,
    Guid OpportunityId,
    string Symbol,
    DateTimeOffset? ArchivedAt,
    string? ArchivedBy)
{
    /// <summary>Whether the opportunity is archived now.</summary>
    public bool IsArchived => ArchivedAt is not null;

    /// <summary>Whether this call wrote the row, rather than reporting a state that was already true.</summary>
    public bool Changed => Change is OpportunityArchiveChange.Archived or OpportunityArchiveChange.Restored;
}

/// <summary>
/// The archive and restore contract (<c>WAVE-3.21</c>, <c>DEC-146</c>). A ticker can leave the tracked list without being
/// deleted — its history stays readable — and come back with the same identifier.
/// </summary>
public interface IOpportunityLifecycleService
{
    /// <summary>Archives a ticker: it leaves the list and stops being polled. A repeat call is a no-op.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the archive is attributed to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityArchiveState?> ArchiveAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Restores an archived ticker: it returns to the list and is polled again. A repeat call is a no-op.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="actor">Principal the restore is attributed to (recorded on no column, kept for symmetry and logs).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityArchiveState?> RestoreAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default lifecycle service: it owns the clock and the vocabulary, and the repository owns the write and the
/// already-in-that-state check. Keeping the mapping here means the routes carry no lifecycle rule.
/// </summary>
public sealed class OpportunityLifecycleService : IOpportunityLifecycleService
{
    private readonly IOpportunityLifecycleRepository _lifecycle;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="lifecycle">Archive and restore writes.</param>
    /// <param name="timeProvider">Clock for the archive instant.</param>
    public OpportunityLifecycleService(IOpportunityLifecycleRepository lifecycle, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _lifecycle = lifecycle;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OpportunityArchiveState?> ArchiveAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        var record = await _lifecycle
            .ArchiveAsync(opportunityId, _timeProvider.GetUtcNow(), actor, cancellationToken)
            .ConfigureAwait(false);

        return record is null
            ? null
            : new OpportunityArchiveState(
                record.Changed ? OpportunityArchiveChange.Archived : OpportunityArchiveChange.AlreadyArchived,
                record.OpportunityId,
                record.Symbol,
                record.ArchivedAt,
                record.ArchivedBy);
    }

    /// <inheritdoc />
    public async Task<OpportunityArchiveState?> RestoreAsync(
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var record = await _lifecycle.RestoreAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        return record is null
            ? null
            : new OpportunityArchiveState(
                record.Changed ? OpportunityArchiveChange.Restored : OpportunityArchiveChange.AlreadyTracked,
                record.OpportunityId,
                record.Symbol,
                record.ArchivedAt,
                record.ArchivedBy);
    }
}
