using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The event intelligence surface (WI-0029): recalibrate an opportunity from a recorded event, read what recalibrated
/// it, read the notifications those recalibrations raised, and acknowledge one. Handlers project the application
/// models and translate a missing record into <c>404</c>; the assessment and the arithmetic live in the domain and the
/// application layer and are never repeated here.
/// </summary>
public static class EventIntelligenceEndpoints
{
    /// <summary>
    /// Maps <c>/api/events/{eventId}/recalibrate</c>, <c>/api/opportunities/{opportunityId}/recalibrations</c>,
    /// <c>/api/notifications</c> and <c>/api/notifications/{notificationId}/read</c>.
    /// </summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqEventIntelligenceEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var events = app.MapGroup("/api/events").WithTags("Event Intelligence");

        events.MapPost("/{eventId:guid}/recalibrate", async (
                Guid eventId,
                bool? isIndustryEvent,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecalibrateAsync(eventId, isIndustryEvent ?? false, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome == EventRecalibrationOutcome.NotFound
                    ? EventNotFound(eventId, isIndustryEvent ?? false)
                    : Results.Ok(result.Recalibration);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("RecalibrateOpportunityFromEvent")
            .WithSummary(
                "Runs the four-step recalibration pipeline for one recorded corporate event: resolve the opportunity " +
                "it belongs to, assess its impact against that opportunity's thesis, decide whether it is material " +
                "and significant, and recompute the composite scores while recording the recalibration and, when the " +
                "event is material, the notification that makes it visible. Industry events are keyed by an integer " +
                "identity, so isIndustryEvent=true currently answers 404 rather than guessing a row. Requires the " +
                "Analytics.Execute capability.");

        var recalibrations = app.MapGroup("/api/opportunities/{opportunityId:guid}/recalibrations")
            .WithTags("Event Intelligence");

        recalibrations.MapGet("/", async (
                Guid opportunityId,
                int? take,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var history = await service
                    .GetRecalibrationsAsync(opportunityId, take ?? 20, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(history);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityRecalibrations")
            .WithSummary(
                "Reads the recorded event recalibrations of an opportunity, newest first, with the impacted " +
                "assumptions, the adjustments applied and the assessment each one produced. Requires the " +
                "Opportunity.Read capability.");

        var notifications = app.MapGroup("/api/notifications").WithTags("Event Intelligence");

        notifications.MapGet("/", async (
                bool? unreadOnly,
                int? take,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var recorded = await service
                    .GetNotificationsAsync(unreadOnly ?? false, take ?? 20, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(recorded);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetNotifications")
            .WithSummary(
                "Reads the notifications a person can see, unread first and newest first; pass unreadOnly=true to " +
                "exclude what has already been acknowledged. Requires the Opportunity.Read capability.");

        notifications.MapPost("/{notificationId:guid}/read", async (
                Guid notificationId,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var acknowledged = await service
                    .MarkNotificationReadAsync(notificationId, cancellationToken)
                    .ConfigureAwait(false);

                return acknowledged is null ? NotificationNotFound(notificationId) : Results.Ok(acknowledged);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("MarkNotificationRead")
            .WithSummary(
                "Records that a person has read a notification, keeping the instant they first read it. Requires the " +
                "Opportunity.Update capability.");

        return app;
    }

    private static IResult EventNotFound(Guid eventId, bool isIndustryEvent) =>
        Results.Problem(
            title: "Event not found",
            detail: $"No {(isIndustryEvent ? "industry" : "corporate")} event is recorded with identifier '{eventId}'.",
            statusCode: StatusCodes.Status404NotFound);

    private static IResult NotificationNotFound(Guid notificationId) =>
        Results.Problem(
            title: "Notification not found",
            detail: $"No notification is recorded with identifier '{notificationId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
