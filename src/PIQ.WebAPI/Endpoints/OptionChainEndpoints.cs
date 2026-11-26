using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded options read surface (<c>WI-0038</c>): the contracts an opportunity actually has, which the volatility
/// surface and the Greeks heatmap plot. The handler is a thin projection over <see cref="IOptionChainService"/> and
/// translates a missing opportunity into <c>404</c>; no query, no pricing and no mapping lives here.
/// </summary>
public static class OptionChainEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/option-chain</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqOptionChainEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var chain = app.MapGroup("/api/opportunities/{opportunityId:guid}/option-chain")
            .WithTags("Market Data");

        chain.MapGet("/", async (
                Guid opportunityId,
                IOptionChainService service,
                CancellationToken cancellationToken) =>
            {
                var recorded = await service
                    .GetAsync(opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return recorded is null ? OpportunityNotFound(opportunityId) : Results.Ok(recorded);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityOptionChain")
            .WithSummary(
                "Reads the option contracts recorded against one opportunity — strike, expiration, implied volatility " +
                "and the five Greeks — ordered by expiration, then strike, then option type. Each number is the column " +
                "the ingestion path wrote; the platform prices nothing and estimates no Greek here. An opportunity " +
                "with no recorded contract answers an empty chain with a note, not an error. Requires the " +
                "Opportunity.Read capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
