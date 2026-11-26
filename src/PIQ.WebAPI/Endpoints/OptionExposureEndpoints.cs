using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded option-chain exposure read (<c>WI-0134</c>): the Greeks an opportunity's recorded contracts carry,
/// bucketed by recorded option type and weighted by recorded open interest. The handler is a thin projection over
/// <see cref="IOptionExposureService"/> and translates a missing opportunity into <c>404</c>; no Greek is estimated here.
/// </summary>
public static class OptionExposureEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/option-exposure</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqOptionExposureEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var exposure = app.MapGroup("/api/opportunities/{opportunityId:guid}/option-exposure")
            .WithTags("Risk Analytics");

        exposure.MapGet("/", async (
                Guid opportunityId,
                IOptionExposureService service,
                CancellationToken cancellationToken) =>
            {
                var recorded = await service
                    .GetAsync(opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return recorded is null ? OpportunityNotFound(opportunityId) : Results.Ok(recorded);
            })
            .RequireAuthorization(PiqCapabilities.RiskExecute)
            .WithName("GetOpportunityOptionExposure")
            .WithSummary(
                "Aggregates the recorded option chain of one opportunity: contracts, open interest and the five Greeks " +
                "bucketed into calls, puts and contracts whose recorded type is neither, each summed as the recorded " +
                "Greek multiplied by the contract's recorded open interest. 'basis' states what the exposure is " +
                "weighted by: no position is recorded, so this is an aggregate of the recorded chain and not a " +
                "portfolio exposure. An opportunity with no recorded contract answers a named absence, not zero " +
                "exposure. Requires the Risk.Execute capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
