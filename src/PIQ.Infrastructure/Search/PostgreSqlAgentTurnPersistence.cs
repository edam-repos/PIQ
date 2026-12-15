using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.Infrastructure.Search;

/// <summary>
/// The durable agent-turn history over the search store (<c>WAVE-6.2</c>, <c>WI-0033</c>, <c>DEC-045</c>): the writer and reader the engine's
/// contract is wired to when a search store is configured.
/// </summary>
/// <remarks>
/// <para>
/// <b>One table, two directions.</b> The same entity serves the write and the read, because they are the same fact — a turn is written
/// once and read many times, and a second projection would be a second thing to keep true.
/// </para>
/// <para>
/// <b>Ordered by the instant, not by insertion.</b> A turn recorded late for an earlier start sorts where its instant says, so a retry
/// or a slow write cannot reorder what a reader sees.
/// </para>
/// </remarks>
public sealed class PostgreSqlAgentTurnPersistence : IAgentTurnPersistence
{
    /// <summary>Most turns one read serves, so a drawer cannot ask the store for a whole history.</summary>
    public const int MaximumTake = 100;

    private readonly PostgreSqlDbContext _db;

    /// <summary>Creates the persistence over the search store's context.</summary>
    /// <param name="db">The PostgreSQL context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="db"/> is null.</exception>
    public PostgreSqlAgentTurnPersistence(PostgreSqlDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        _db = db;
    }

    /// <inheritdoc />
    public async ValueTask WriteAsync(AgentTurnEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var stored = await _db.AgentTurns
            .FirstOrDefaultAsync(turn => turn.TurnId == entry.TurnId, cancellationToken)
            .ConfigureAwait(false);

        if (stored is null)
        {
            _db.AgentTurns.Add(entry);
        }
        else
        {
            stored.CorrelationId = entry.CorrelationId;
            stored.Role = entry.Role;
            stored.Sender = entry.Sender;
            stored.ModelId = entry.ModelId;
            stored.Outcome = entry.Outcome;
            stored.Detail = entry.Detail;
            stored.AnswerText = entry.AnswerText;
            stored.RequestFingerprint = entry.RequestFingerprint;
            stored.ResponseFingerprint = entry.ResponseFingerprint;
            stored.EvidenceFingerprint = entry.EvidenceFingerprint;
            stored.OpportunityId = entry.OpportunityId;
            stored.StartedAtUtc = entry.StartedAtUtc;
            stored.DurationMilliseconds = entry.DurationMilliseconds;
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<AgentTurnEntry>> ReadRecentAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var size = Math.Clamp(take, 1, MaximumTake);

        var turns = await _db.AgentTurns
            .AsNoTracking()
            .OrderByDescending(turn => turn.StartedAtUtc)
            .Take(size)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return turns;
    }
}
