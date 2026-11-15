namespace PIQ.Application.Analytics;

/// <summary>
/// The four-step event recalibration pipeline (WI-0029): resolve the opportunity an ingested event belongs to, assess
/// what the event does to the thesis it touches, decide whether it is material enough to move scores and to be
/// surfaced, and recalibrate the opportunity's composite scores while recording why.
/// </summary>
/// <remarks>
/// Every step leaves a trace in one record: the recalibration carries the implicated assumptions, the significance
/// decision, the adjustments applied and the assessment it produced, and a material event additionally raises a
/// notification a person can read. A score that moved without a person moving it must never be silent
/// (<c>AGENTS.md</c> §1, DEC-033).
/// </remarks>
public interface IEventImpactService
{
    /// <summary>
    /// Runs the pipeline for one recorded event: assesses its impact against the opportunity's thesis, applies the
    /// derived score movement through <see cref="IOpportunityMetricsService"/>, records the recalibration and, when the
    /// event is material, raises the notification that makes it visible.
    /// </summary>
    /// <param name="eventId">Identifier of the recorded corporate or industry event.</param>
    /// <param name="isIndustryEvent">
    /// Whether the identifier names an industry event rather than a corporate one. Industry events are keyed by an
    /// integer identity, so a <see cref="Guid"/> cannot address one; pass <c>true</c> only to ask the question, and use
    /// <see cref="RecalibrateIndustryEventAsync"/> to run the pipeline for one.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded recalibration and its notification, or a not-found outcome.</returns>
    Task<EventRecalibrationResult> RecalibrateAsync(
        Guid eventId,
        bool isIndustryEvent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the same four-step pipeline for a recorded industry or macroeconomic event, addressed by the integer
    /// identity the owned row actually has. An industry event records no measured movement (PIQ 05 keeps macro events
    /// qualitative), so its recalibration is material only in classification and never moves a score; what it records
    /// is that the event was assessed against the thesis and what that assessment concluded.
    /// </summary>
    /// <param name="eventId">Integer identifier of the recorded industry event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded recalibration, or a not-found outcome.</returns>
    Task<EventRecalibrationResult> RecalibrateIndustryEventAsync(
        int eventId,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the recorded recalibrations of an opportunity, newest first.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded recalibrations; empty when the opportunity has none.</returns>
    Task<IReadOnlyList<EventRecalibrationModel>> GetRecalibrationsAsync(
        Guid opportunityId,
        int take = 20,
        CancellationToken cancellationToken = default);

    /// <summary>Reads the notifications a person can see, unread first and newest first.</summary>
    /// <param name="unreadOnly">Whether acknowledged notifications are excluded.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded notifications.</returns>
    Task<IReadOnlyList<UserNotificationModel>> GetNotificationsAsync(
        bool unreadOnly = false,
        int take = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records that a person acknowledged a notification. Acknowledging twice keeps the first instant: the moment the
    /// notification was actually read is the fact, and a later call cannot move it.
    /// </summary>
    /// <param name="notificationId">Identifier of the notification.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The acknowledged notification, or <c>null</c> when it does not exist.</returns>
    Task<UserNotificationModel?> MarkNotificationReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);
}
