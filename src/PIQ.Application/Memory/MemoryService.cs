using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Memory;

/// <summary>
/// The Digital Investment Memory as a service (<c>WI-0033</c>): record a post-mortem, a lesson or an outcome narrative
/// through the rules, and search the records together with the indexed facts.
/// </summary>
public interface IMemoryService
{
    /// <summary>Validates and stores a memory record.</summary>
    /// <param name="draft">What the caller submitted.</param>
    /// <param name="author">Principal writing the record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored record, or the rule the draft broke.</returns>
    Task<MemoryRecordValidation> RecordAsync(
        MemoryRecordDraft draft,
        string author,
        CancellationToken cancellationToken = default);

    /// <summary>Reads one memory record by identity.</summary>
    /// <param name="memoryRecordId">Record to read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The record, or <c>null</c>.</returns>
    Task<MemoryRecord?> FindAsync(Guid memoryRecordId, CancellationToken cancellationToken = default);

    /// <summary>Searches memory records and indexed facts through <c>tsvector</c>.</summary>
    /// <param name="query">Search parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Ranked hits.</returns>
    Task<IReadOnlyList<MemorySearchResult>> SearchAsync(
        MemorySearchQuery query,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Default <see cref="IMemoryService"/>: the rules decide, the repository stores, the clock comes from the platform.
/// </summary>
public sealed class MemoryService : IMemoryService
{
    private readonly IMemoryRepository _memory;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="memory">Digital Investment Memory repository.</param>
    /// <param name="timeProvider">Clock for the recorded instant.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MemoryService(IMemoryRepository memory, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _memory = memory;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<MemoryRecordValidation> RecordAsync(
        MemoryRecordDraft draft,
        string author,
        CancellationToken cancellationToken = default)
    {
        var validation = MemoryRecordRules.Validate(
            draft,
            author,
            _timeProvider.GetUtcNow().UtcDateTime);

        if (!validation.IsValid)
        {
            return validation;
        }

        var stored = await _memory.AddAsync(validation.Record!, cancellationToken).ConfigureAwait(false);

        return MemoryRecordValidation.Accepted(stored);
    }

    /// <inheritdoc />
    public Task<MemoryRecord?> FindAsync(Guid memoryRecordId, CancellationToken cancellationToken = default) =>
        _memory.FindAsync(memoryRecordId, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<MemorySearchResult>> SearchAsync(
        MemorySearchQuery query,
        CancellationToken cancellationToken = default) =>
        _memory.SearchAsync(query, cancellationToken);
}
