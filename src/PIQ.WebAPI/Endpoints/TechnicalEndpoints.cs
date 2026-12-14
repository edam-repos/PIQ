using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The technical read surface (<c>WAVE-4.9</c>, PIQ 09 §3.5): the cup-and-handle state over the recorded sessions. It is a
/// geometry, not a signal — the answer carries the measurement, the rule set that produced it and the projections the pattern
/// itself defines, and the route computes nothing (<c>DEC-187</c>).
/// </summary>
public static class TechnicalEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/technical/cup-and-handle</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqTechnicalEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var technical = app.MapGroup("/api/opportunities/{opportunityId:guid}/technical")
            .WithTags("Technical");

        technical.MapGet("/cup-and-handle", async (
                Guid opportunityId,
                ICupAndHandleService service,
                CancellationToken cancellationToken) =>
            {
                var read = await service.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);
                return read is null ? OpportunityNotFound(opportunityId) : Results.Ok(read);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetCupAndHandle")
            .WithSummary(
                "Reads PIQ 09 §3.5's cup-and-handle detection over the recorded sessions: the state (CupForming, HandleForming, " +
                "PivotCleared or NotAPattern), the geometry measured (the two rims, the bottom, the depth, the cup's length, the " +
                "U-shape count, the prior uptrend, the handle and the pivot), the pattern's own projections (target = pivot + " +
                "depth, stop distance reported out of band rather than adjusted), the rule set with every tolerance and its " +
                "source, and a fingerprint of the bars read. A series too short to measure answers a named absence, not " +
                "NotAPattern. It is a state, not a signal: it never enters or moves a valuation and no provider is called. " +
                "Requires the Opportunity.Read capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
