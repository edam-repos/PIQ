using PIQ.Application.Analytics;
using PIQ.Application.Search;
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
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecalibrateAsync(eventId, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome == EventRecalibrationOutcome.NotFound
                    ? EventNotFound(eventId)
                    : Results.Ok(result.Recalibration);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("RecalibrateOpportunityFromEvent")
            .WithSummary(
                "Runs the four-step recalibration pipeline for one recorded corporate event: resolve the opportunity " +
                "it belongs to, assess its impact against that opportunity's thesis, decide whether it is material " +
                "and significant, and recompute the composite scores while recording the recalibration and, when the " +
                "event is material, the notification that makes it visible. Industry events are keyed by an integer " +
                "identity rather than a Guid and are addressed by their own route, " +
                "POST /api/events/industry/{eventId:int}/recalibrate, so there is no flag to pass here. Requires the " +
                "Analytics.Execute capability.");

        // The industry table's key is an integer identity, which a Guid-shaped route cannot carry. A route of its own is
        // the honest surface for a row that really does have another key, and it retires the 404 dead end (WI-0086).
        events.MapPost("/industry/{eventId:int}/recalibrate", async (
                int eventId,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecalibrateIndustryEventAsync(eventId, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome == EventRecalibrationOutcome.NotFound
                    ? IndustryEventNotFound(eventId)
                    : Results.Ok(result.Recalibration);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("RecalibrateOpportunityFromIndustryEvent")
            .WithSummary(
                "Runs the same four-step recalibration pipeline for one recorded industry or macroeconomic event, " +
                "addressed by the integer identity the table actually has. An industry event records a " +
                "classification but no measured movement, so its recalibration is immaterial by construction and " +
                "raises no notification; the row still records that it was assessed. Requires the Analytics.Execute " +
                "capability.");

        // The jsonb rows ingestion writes were reachable only in process until this route existed (WI-0080): a client
        // could neither see what was stored nor filter it by the containment predicate the GIN index serves.
        events.MapGet("/metadata", async (
                Guid? opportunityId,
                string? eventType,
                string? contains,
                int? take,
                IEventMetadataQueryService service,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var recorded = await service
                        .GetAsync(opportunityId, eventType, contains, take ?? 100, cancellationToken)
                        .ConfigureAwait(false);

                    return Results.Ok(recorded);
                }
                catch (ArgumentException exception)
                {
                    // The only argument the store cannot serve is a containment filter that is not a JSON object; that
                    // is the caller's mistake and is answered as one rather than as a failed query.
                    return Results.Problem(
                        title: "Invalid metadata filter",
                        detail: exception.Message,
                        statusCode: StatusCodes.Status400BadRequest);
                }
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("SearchEventMetadata")
            .WithSummary(
                "Reads the event metadata ingestion writes to PostgreSQL jsonb, newest first, filtered by " +
                "opportunityId, eventType and a JSON containment filter (contains, for example " +
                "{\"eventClass\":\"IndustryEvent\"}). Requires the Opportunity.Read capability.");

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
                Guid? opportunityId,
                int? take,
                IEventImpactService service,
                CancellationToken cancellationToken) =>
            {
                var recorded = await service
                    .GetNotificationsAsync(unreadOnly ?? false, take ?? 20, opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(recorded);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetNotifications")
            .WithSummary(
                "Reads the notifications a person can see, unread first and newest first; pass unreadOnly=true to " +
                "exclude what has already been acknowledged, or opportunityId to read one opportunity's notifications. " +
                "Requires the Opportunity.Read capability.");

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

    private static IResult EventNotFound(Guid eventId) =>
        Results.Problem(
            title: "Event not found",
            detail: $"No corporate event is recorded with identifier '{eventId}'. An industry event is looked up by its integer identity instead.",
            statusCode: StatusCodes.Status404NotFound);

    private static IResult IndustryEventNotFound(int eventId) =>
        Results.Problem(
            title: "Event not found",
            detail: $"No industry event is recorded with identity '{eventId}'.",
            statusCode: StatusCodes.Status404NotFound);

    private static IResult NotificationNotFound(Guid notificationId) =>        Results.Problem(
            title: "Notification not found",
            detail: $"No notification is recorded with identifier '{notificationId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
