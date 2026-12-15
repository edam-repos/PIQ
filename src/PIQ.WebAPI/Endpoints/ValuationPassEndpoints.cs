using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The group-scoped valuation pass (<c>WAVE-6.8</c>, <c>WI-0335</c>): a plan that states what it would assess, and a run that assesses the tickers
/// whose inputs exist — the group's members, or every tracked ticker when no group is named.
/// </summary>
public static class ValuationPassEndpoints
{
    /// <summary>The body a run accepts.</summary>
    /// <param name="GroupId">Group to scope to, or <c>null</c> for every tracked ticker.</param>
    /// <param name="IncludeArchived">Whether archived tickers are included.</param>
    public sealed record ValuationPassRequest(Guid? GroupId, bool? IncludeArchived);

    /// <summary>Maps <c>/api/valuation/pass</c> and its <c>/plan</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqValuationPassEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/valuation/pass/plan", async (
                string? groupId,
                bool? includeArchived,
                IValuationPassService service,
                CancellationToken cancellationToken) =>
            {
                // An empty scope parameter is "all tracked tickers", not a binding failure; a malformed one is a 400 naming the field.
                Guid? scope = null;

                if (!string.IsNullOrWhiteSpace(groupId) && !Guid.TryParse(groupId, out var parsed))
                {
                    return Results.Problem(
                        title: "The scope could not be read",
                        detail: $"'{groupId}' is not a ticker group identifier.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                else if (!string.IsNullOrWhiteSpace(groupId))
                {
                    scope = Guid.Parse(groupId);
                }

                var plan = await service
                    .PlanAsync(scope, includeArchived ?? false, cancellationToken)
                    .ConfigureAwait(false);

                return plan is null
                    ? Results.Problem(
                        title: "Group not found",
                        detail: $"No ticker group is recorded with identifier '{groupId}'.",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(plan);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithTags("Valuation")
            .WithName("PlanValuationPass")
            .WithSummary(
                "Plans the group-scoped valuation pass without writing anything: the group's members (or every tracked ticker when no group is " +
                "named, archived excluded unless asked for), each ticker's readiness, and how many the pass could assess. A ticker without the " +
                "analyst's assumptions is reported as skipped rather than assessed from a default. Requires the Opportunity.Read capability.");

        app.MapPost("/api/valuation/pass", async (
                ValuationPassRequest? request,
                HttpContext http,
                IValuationPassService service,
                CancellationToken cancellationToken) =>
            {
                var actor = http.User.Identity?.Name;
                var result = await service
                    .RunAsync(
                        request?.GroupId,
                        request?.IncludeArchived ?? false,
                        string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
                        cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode == StatusCodes.Status200OK
                    ? Results.Ok(result.Report)
                    : Results.Problem(
                        title: "The valuation pass did not run",
                        detail: result.Problem,
                        statusCode: result.StatusCode);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithTags("Valuation")
            .WithName("RunValuationPass")
            .WithSummary(
                "Runs the valuation pass: for every ready ticker in the scope it records the MOIF assessment and the valuation assessment, and for " +
                "every other ticker it reports what it lacks. The report names the scope, the counts and each ticker's outcome, so a skipped ticker " +
                "is distinguishable from one the pass never reached. Requires the Opportunity.Update capability.");

        return app;
    }
}
