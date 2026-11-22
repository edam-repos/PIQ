using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Infrastructure.Persistence.Repositories;

/// <summary>
/// SQL Server implementation of <see cref="IEventRecalibrationRepository"/> (WI-0029). Every read is untracked and
/// ordered by a natural key, so the same recorded event always implicates the same assumptions and produces the same
/// notification; the writes stage a recalibration and a notification and commit them together.
/// </summary>
/// <remarks>
/// The two event tables carry their owner as a shadow foreign key and expose no navigation property, so the owning
/// opportunity is read with <see cref="EF.Property{TProperty}"/> rather than inferred. An event that resolves to no
/// opportunity is reported as missing instead of being reassigned to a plausible one.
/// </remarks>
public sealed class EventRecalibrationRepository : IEventRecalibrationRepository
{
    /// <summary>Calendar days before the event a reaction measurement reads, for its sixty-session baseline.</summary>
    private const int ReactionLookbackDays = 200;

    /// <summary>Calendar days after the event a reaction measurement reads, for its five-session window.</summary>
    private const int ReactionLookaheadDays = 21;

    private readonly SqlServerDbContext _db;

    /// <summary>Creates the repository.</summary>
    /// <param name="db">Relational system of record.</param>
    public EventRecalibrationRepository(SqlServerDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    /// <inheritdoc />
    public async Task<CorporateEventSource?> FindCorporateEventAsync(
        Guid eventId,
        CancellationToken cancellationToken = default)
    {
        var match = await _db.CorporateEvents
            .AsNoTracking()
            .Where(recorded => EF.Property<Guid>(recorded, "Id") == eventId)
            .Select(recorded => new
            {
                OpportunityId = EF.Property<Guid>(recorded, "OpportunityId"),
                Event = recorded,
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return match is null ? null : new CorporateEventSource(match.OpportunityId, match.Event);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The owned rows are reached through the opportunity aggregate because that is the only navigation the model
    /// exposes for them, and the key is compared as the integer identity the table actually has. A Guid-keyed caller
    /// therefore cannot address one; that is a fact about the schema, not a lookup this repository can work around.
    /// </remarks>
    public async Task<IndustryEventSource?> FindIndustryEventAsync(
        int eventId,
        CancellationToken cancellationToken = default)
    {
        var match = await _db.Opportunities
            .AsNoTracking()
            .SelectMany(
                opportunity => opportunity.IndustryProfile.IndustryEvents,
                (opportunity, recorded) => new
                {
                    OpportunityId = opportunity.OpportunityId,
                    EventId = EF.Property<int>(recorded, "Id"),
                    Event = recorded,
                })
            .Where(row => row.EventId == eventId)
            .Select(row => new { row.OpportunityId, row.Event })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return match is null ? null : new IndustryEventSource(match.OpportunityId, match.Event);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Assumption>> GetAssumptionsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Theses
            .AsNoTracking()
            .Where(thesis => EF.Property<Guid>(thesis, "OpportunityId") == opportunityId)
            .SelectMany(thesis => thesis.Assumptions)
            .OrderBy(assumption => assumption.AssumptionId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The window is bounded in calendar days rather than in sessions because SQL Server is asked for rows, not for a
    /// trading calendar: two hundred days is comfortably more than the sixty sessions the measurement needs, and three
    /// weeks after the event is comfortably more than its five-session window. A row whose close is not positive cannot
    /// be an entry or an exit, so it is excluded here as well as by the measurement.
    /// </remarks>
    public async Task<IReadOnlyList<TradeBar>> GetReactionBarsAsync(
        Guid opportunityId,
        DateTime eventDate,
        CancellationToken cancellationToken = default)
    {
        var from = eventDate.AddDays(-ReactionLookbackDays);
        var to = eventDate.AddDays(ReactionLookaheadDays);

        return await _db.TradeBars
            .AsNoTracking()
            .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId
                && bar.TradingDate >= from
                && bar.TradingDate <= to
                && bar.Close > 0m)
            .OrderBy(bar => bar.TradingDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<EventRecalibration> AddRecalibrationAsync(
        EventRecalibration recalibration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recalibration);

        await _db.EventRecalibrations.AddAsync(recalibration, cancellationToken).ConfigureAwait(false);

        return recalibration;
    }

    /// <inheritdoc />
    public async Task<UserNotification> AddNotificationAsync(
        UserNotification notification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        await _db.UserNotifications.AddAsync(notification, cancellationToken).ConfigureAwait(false);

        return notification;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EventRecalibration>> GetRecalibrationsAsync(
        Guid opportunityId,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(take, 1, 200);

        return await _db.EventRecalibrations
            .AsNoTracking()
            .Where(recalibration => recalibration.OpportunityId == opportunityId)
            .OrderByDescending(recalibration => recalibration.OccurredAt)
            .ThenByDescending(recalibration => recalibration.RecalibrationId)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserNotification>> GetNotificationsAsync(
        bool unreadOnly,
        int take = 20,
        Guid? opportunityId = null,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(take, 1, 200);
        var query = _db.UserNotifications.AsNoTracking();

        if (unreadOnly)
        {
            query = query.Where(notification => !notification.IsRead);
        }

        if (opportunityId is { } scoped)
        {
            query = query.Where(notification => notification.OpportunityId == scoped);
        }

        return await query
            .OrderBy(notification => notification.IsRead)
            .ThenByDescending(notification => notification.CreatedAt)
            .ThenBy(notification => notification.NotificationId)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<UserNotification?> FindNotificationForUpdateAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        return await _db.UserNotifications
            .FirstOrDefaultAsync(
                notification => notification.NotificationId == notificationId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
