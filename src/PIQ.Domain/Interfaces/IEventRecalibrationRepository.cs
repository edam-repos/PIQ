using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// A recorded corporate event together with the opportunity that owns it. The event row itself carries no navigation
/// property to its opportunity (the link is a shadow foreign key), so the owner is read explicitly and travels with
/// the event: a recalibration that could not name the opportunity whose score it moved would be an orphan record.
/// </summary>
/// <param name="OpportunityId">Opportunity the event is filed against.</param>
/// <param name="Event">The recorded event.</param>
public sealed record CorporateEventSource(Guid OpportunityId, CorporateEvent Event);

/// <summary>
/// A recorded industry or macroeconomic event together with the opportunity that owns it. Industry events live in an
/// owned collection of the opportunity's industry profile and are keyed by an integer identity, so they are reached
/// through that aggregate; the owner identifier is read from the same shadow foreign key the rest of the pipeline uses.
/// </summary>
/// <param name="OpportunityId">Opportunity the industry event is filed against.</param>
/// <param name="Event">The recorded industry event.</param>
public sealed record IndustryEventSource(Guid OpportunityId, IndustryEvent Event);

/// <summary>
/// Read and write contract for the event recalibration pipeline (WI-0029): find the opportunity an event belongs to,
/// read the thesis assumptions the event's text may implicate, and persist the recalibration and the notification it
/// raises as one unit of work. The arithmetic is not here — this contract only moves recorded facts.
/// </summary>
public interface IEventRecalibrationRepository
{
    /// <summary>Finds the opportunity that owns a recorded corporate event.</summary>
    /// <param name="eventId">Identifier of the recorded event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The event with its owner, or <c>null</c> when no such event is recorded.</returns>
    Task<CorporateEventSource?> FindCorporateEventAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>Finds the opportunity that owns a recorded industry or macroeconomic event.</summary>
    /// <param name="eventId">Identifier of the recorded event, which is the integer identity of the owned row.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The event with its owner, or <c>null</c> when no such event is recorded.</returns>
    Task<IndustryEventSource?> FindIndustryEventAsync(int eventId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the explicit assumptions of an opportunity's thesis, ordered by identifier so the same recorded thesis
    /// always implicates the same assumptions in the same order.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The assumptions; empty when no thesis or no assumption is recorded.</returns>
    Task<IReadOnlyList<Assumption>> GetAssumptionsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the recorded sessions around an event so its price reaction can be measured: the sessions before the
    /// date, which form the baseline the price was already drifting on, and the sessions after it, which form the
    /// reaction window. Only the sessions the measurement can use are read, and they are ordered oldest first so the
    /// entry and the exit cannot be swapped by a caller.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="eventDate">Date the event occurred.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded sessions in the window, oldest first; empty when none are recorded.</returns>
    Task<IReadOnlyList<TradeBar>> GetReactionBarsAsync(
        Guid opportunityId,
        DateTime eventDate,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a recalibration row.</summary>
    /// <param name="recalibration">Recalibration to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The staged recalibration.</returns>
    Task<EventRecalibration> AddRecalibrationAsync(
        EventRecalibration recalibration,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a notification row.</summary>
    /// <param name="notification">Notification to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The staged notification.</returns>
    Task<UserNotification> AddNotificationAsync(
        UserNotification notification,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded recalibrations of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded recalibrations.</returns>
    Task<IReadOnlyList<EventRecalibration>> GetRecalibrationsAsync(
        Guid opportunityId,
        int take = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the notifications a person can see: unread first, newest first, so the list is ordered the way the
    /// notification centre shows it.
    /// </summary>
    /// <param name="unreadOnly">Whether acknowledged notifications are excluded.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="opportunityId">
    /// When supplied, only notifications concerning that opportunity are returned. The filter belongs here rather than
    /// in a caller that would otherwise page a global list and drop rows it did not recognise: filtering after the page
    /// limit can report "none" while a matching row sits outside the window (<c>DEC-067</c>).
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded notifications.</returns>
    Task<IReadOnlyList<UserNotification>> GetNotificationsAsync(
        bool unreadOnly,
        int take = 20,
        Guid? opportunityId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Loads a notification for change tracking so a person's acknowledgement can be recorded on it.</summary>
    /// <param name="notificationId">Identifier of the notification.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tracked notification, or <c>null</c> when it does not exist.</returns>
    Task<UserNotification?> FindNotificationForUpdateAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);

    /// <summary>Commits the staged recalibration and notification as one unit of work.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
