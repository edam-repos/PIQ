using Microsoft.Extensions.DependencyInjection;
using PIQ.AgentEngine.Audit;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.WebAPI.Hosting;

/// <summary>
/// The durable agent-turn store the host wires to the engine (<c>WAVE-6.2</c>, <c>WI-0033</c>): the engine's audit sink and reader over the
/// search store, so a turn outlives the process that ran it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Singleton over a scoped store.</b> The engine's sink is a singleton and the persistence reads through a request's unit of work, so
/// this adapter creates a scope per call — the same shape the rest of the host uses to touch the database from a long-lived component.
/// </para>
/// <para>
/// <b>Two contracts, one row.</b> The write and the read are the same fact; the adapter maps between the engine's record and the store's
/// entry in one place, so neither layer learns the other's shape.
/// </para>
/// </remarks>
public sealed class DurableAgentTurnStore : IAgentTurnAuditSink, IAgentTurnReader
{
    private readonly IServiceScopeFactory _scopes;

    /// <summary>Creates the adapter.</summary>
    /// <param name="scopes">Scope factory the persistence is resolved from.</param>
    /// <exception cref="ArgumentNullException"><paramref name="scopes"/> is null.</exception>
    public DurableAgentTurnStore(IServiceScopeFactory scopes)
    {
        ArgumentNullException.ThrowIfNull(scopes);

        _scopes = scopes;
    }

    /// <inheritdoc />
    public async ValueTask RecordAsync(AgentTurnRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);

        using var scope = _scopes.CreateScope();
        var persistence = scope.ServiceProvider.GetRequiredService<IAgentTurnPersistence>();

        await persistence.WriteAsync(ToEntry(record), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<AgentTurnRecord>> ReadRecentAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopes.CreateScope();
        var persistence = scope.ServiceProvider.GetRequiredService<IAgentTurnPersistence>();

        var entries = await persistence.ReadRecentAsync(take, cancellationToken).ConfigureAwait(false);

        return entries.Select(ToRecord).ToArray();
    }

    private static AgentTurnEntry ToEntry(AgentTurnRecord record) => new()
    {
        TurnId = record.TurnId,
        CorrelationId = record.CorrelationId,
        Role = record.Role.ToString(),
        Sender = record.Sender.ToString(),
        ModelId = record.ModelId,
        Outcome = record.Outcome.ToString(),
        Detail = record.Detail,
        AnswerText = record.AnswerText,
        RequestFingerprint = record.RequestFingerprint,
        ResponseFingerprint = record.ResponseFingerprint,
        EvidenceFingerprint = record.EvidenceFingerprint,
        OpportunityId = record.OpportunityId,
        StartedAtUtc = record.StartedAtUtc,
        DurationMilliseconds = record.DurationMilliseconds,
    };

    private static AgentTurnRecord ToRecord(AgentTurnEntry entry) => new()
    {
        TurnId = entry.TurnId,
        CorrelationId = entry.CorrelationId,
        Role = Enum.Parse<PIQ.Domain.Security.PiqAgentRole>(entry.Role),
        Sender = Enum.Parse<PIQ.Domain.Security.PiqAgentRole>(entry.Sender),
        ModelId = entry.ModelId,
        Outcome = Enum.Parse<AgentTurnOutcome>(entry.Outcome),
        Detail = entry.Detail,
        AnswerText = entry.AnswerText,
        RequestFingerprint = entry.RequestFingerprint,
        ResponseFingerprint = entry.ResponseFingerprint,
        EvidenceFingerprint = entry.EvidenceFingerprint,
        OpportunityId = entry.OpportunityId,
        StartedAtUtc = entry.StartedAtUtc,
        DurationMilliseconds = entry.DurationMilliseconds,
    };
}
