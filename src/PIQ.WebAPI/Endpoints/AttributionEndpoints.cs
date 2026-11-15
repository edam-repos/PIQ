using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The total return attribution surface (WI-0027): read what a position's return came from, and attribute the recorded
/// window now. Handlers project the application models and translate a missing opportunity into <c>404</c>; the
/// decomposition itself lives in the domain.
/// </summary>
public static class AttributionEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/attribution</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqAttributionEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var attribution = app.MapGroup("/api/opportunities/{opportunityId:guid}/attribution")
            .WithTags("Analytics");

        attribution.MapGet("/", async (
                Guid opportunityId,
                int? take,
                IPerformanceAttributionService service,
                CancellationToken cancellationToken) =>
            {
                var state = await service
                    .GetStateAsync(opportunityId, take ?? 10, cancellationToken)
                    .ConfigureAwait(false);

                return state is null ? OpportunityNotFound(opportunityId) : Results.Ok(state);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetPerformanceAttribution")
            .WithSummary(
                "Reads the recorded attribution of an opportunity's return into capital gain, option premium, " +
                "dividends, Sharpe ratio and maximum drawdown. Requires the Opportunity.Read capability.");

        attribution.MapPost("/", async (
                Guid opportunityId,
                IPerformanceAttributionService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .AttributeAsync(opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome switch
                {
                    PerformanceAttributionOutcome.NotFound => OpportunityNotFound(opportunityId),
                    PerformanceAttributionOutcome.NotAttributable => Results.Problem(
                        title: "The recorded window cannot be attributed",
                        detail: result.Explanation,
                        statusCode: StatusCodes.Status409Conflict),
                    _ => Results.Ok(result.Attribution),
                };
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("AttributePerformance")
            .WithSummary(
                "Decomposes the recorded return for the latest session and records it against that date. Returns " +
                "409 when the recorded window is too short to attribute. Requires the Analytics.Execute capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
