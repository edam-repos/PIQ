using PIQ.Application.MarketData;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The bulk historical read (<c>WAVE-5.2</c>, <c>WI-0297</c>): the plan that states its request count before anything is spent, and
/// the run that writes through the connector and the one ingestion path. It is a provider publish, not a valuation read: the
/// plan is <c>Opportunity.Read</c>, the run <c>Opportunity.Update</c>.
/// </summary>
public static class BulkHistoryEndpoints
{
    /// <summary>Maps <c>/api/market-data/bulk-history</c> and its <c>/plan</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqBulkHistoryEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/market-data/bulk-history").WithTags("Market Data");

        group.MapGet("/plan", async (
                int? years,
                IBulkHistoryService service,
                CancellationToken cancellationToken) =>
            {
                var plan = await service
                    .PlanAsync(years ?? BulkHistoryPlanner.DefaultYears, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(plan);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("PlanBulkHistory")
            .WithSummary(
                "Plans a bulk historical end-of-day read without calling a provider: one request per tracked ticker per calendar " +
                "year (the current year ending today), the request count it would spend, and the windows themselves, oldest first. " +
                "The plan is the budget's unit — a run that exceeds its ceiling is refused before the first request. Requires the " +
                "Opportunity.Read capability.");

        group.MapPost("/", async (
                int? years,
                int? maximumRequests,
                IBulkHistoryService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RunAsync(
                        years ?? BulkHistoryPlanner.DefaultYears,
                        maximumRequests ?? 0,
                        fetch: null,
                        cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode == StatusCodes.Status200OK
                    ? Results.Ok(result.Report)
                    : Results.Problem(
                        title: "The bulk history run did not start",
                        detail: result.Problem,
                        statusCode: result.StatusCode);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("RunBulkHistory")
            .WithSummary(
                "Runs the bulk historical end-of-day read: one provider request per tracked ticker per calendar year, each window " +
                "written through the single ingestion path with its provenance, and a report of what every window wrote or why it " +
                "failed. A plan over the request ceiling is refused (409) with the count it would have spent; a failed window " +
                "names its reason and leaves the rest of the read intact. Requires the Opportunity.Update capability.");

        return app;
    }
}
