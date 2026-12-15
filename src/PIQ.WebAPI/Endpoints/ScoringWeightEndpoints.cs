using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The applied MOIF weight contract (<c>WAVE-6.3</c>, <c>WI-0323</c>): the set every opportunity score is a mean under, and the reviewed
/// action that changes it — a code change no longer required, an audit trail always.
/// </summary>
public static class ScoringWeightEndpoints
{
    /// <summary>Maps <c>/api/analytics/scoring-weights</c> and its <c>/apply</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqScoringWeightEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var weights = app.MapGroup("/api/analytics/scoring-weights").WithTags("Analytics");

        weights.MapGet("/", async (IScoringWeightService service, CancellationToken cancellationToken) =>
            {
                var read = await service.GetAsync(cancellationToken).ConfigureAwait(false);

                return Results.Ok(read);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetScoringWeights")
            .WithSummary(
                "Reads the MOIF weight contract the platform scores under: the active set (or the baseline with the reason it is used), " +
                "every applied version newest first, and the note that says which is active. A score names the version it used, so this is " +
                "what that name means. Requires the Opportunity.Read capability.");

        weights.MapPost("/apply", async (
                ScoringWeightApplyRequest request,
                HttpContext http,
                IScoringWeightService service,
                CancellationToken cancellationToken) =>
            {
                var appliedBy = http.User.Identity?.Name;
                var result = await service
                    .ApplyAsync(
                        request,
                        string.IsNullOrWhiteSpace(appliedBy) ? "unknown" : appliedBy,
                        cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode == StatusCodes.Status200OK
                    ? Results.Ok(result.Read)
                    : Results.Problem(
                        title: "The weight contract was not applied",
                        detail: result.Problem,
                        statusCode: result.StatusCode);
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("ApplyScoringWeights")
            .WithSummary(
                "Applies a reviewed MOIF weight contract: seven weights in dimension order, each inside the documented band and summing to " +
                "one, under the next version identifier. A set that does not form a contract is 400 with the reason, a version already " +
                "applied is 409, and the applied set becomes what every subsequent score names. Requires the Administration.Manage " +
                "capability.");

        return app;
    }
}
