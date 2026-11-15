using PIQ.Application.Financials;
using PIQ.Application.Opportunities;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The canonical opportunity read surface (WI-0019, WI-0020): the endpoints that finally replace the
/// <c>WAVE-1.2</c> placeholder. Every handler is a thin projection over <see cref="IOpportunityQueryService"/>
/// or the financial service — no query and no mapping lives here, and no EF entity reaches the response.
/// </summary>
public static class OpportunityEndpoints
{
    /// <summary>Maps <c>/api/opportunities</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqOpportunityEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var opportunities = app.MapGroup("/api/opportunities").WithTags("Opportunities");

        opportunities.MapGet("/", async (
                string? symbol,
                string? sector,
                string? industry,
                int? skip,
                int? take,
                IOpportunityQueryService service,
                CancellationToken cancellationToken) =>
            {
                var page = await service
                    .ListAsync(
                        new OpportunityQueryFilter(symbol, sector, industry, skip ?? 0, take ?? 100),
                        cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(page);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListOpportunities")
            .WithSummary(
                "Lists canonical opportunities, filterable by ticker, sector and industry. " +
                "Requires the Opportunity.Read capability.");

        opportunities.MapGet("/{opportunityId:guid}", async (
                Guid opportunityId,
                IOpportunityQueryService service,
                CancellationToken cancellationToken) =>
            {
                var detail = await service.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return detail is null
                    ? Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No canonical opportunity '{opportunityId}' is recorded.",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(detail);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunity")
            .WithSummary("Reads one canonical opportunity. Requires the Opportunity.Read capability.");

        opportunities.MapGet("/by-symbol/{symbol}", async (
                string symbol,
                IOpportunityQueryService service,
                CancellationToken cancellationToken) =>
            {
                var detail = await service.GetBySymbolAsync(symbol, cancellationToken).ConfigureAwait(false);

                return detail is null
                    ? Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No canonical opportunity holds the symbol '{symbol}'.",
                        statusCode: StatusCodes.Status404NotFound)
                    : Results.Ok(detail);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityBySymbol")
            .WithSummary("Reads one canonical opportunity by ticker. Requires the Opportunity.Read capability.");

        opportunities.MapGet("/{opportunityId:guid}/financials", async (
                Guid opportunityId,
                IOpportunityQueryService queries,
                IFinancialPerformanceService financials,
                CancellationToken cancellationToken) =>
            {
                // The opportunity is checked first so an unknown identifier is a 404, not an empty history that
                // reads like "this company reported nothing".
                if (await queries.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false) is null)
                {
                    return Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No canonical opportunity '{opportunityId}' is recorded.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                var history = await financials
                    .GetHistoryAsync(opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(history);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityFinancials")
            .WithSummary(
                "Reads reported financial history, segment performance and year-over-year growth for one " +
                "opportunity. Requires the Opportunity.Read capability.");

        opportunities.MapGet("/{opportunityId:guid}/financials/year-over-year", async (
                Guid opportunityId,
                IOpportunityQueryService queries,
                IFinancialPerformanceService financials,
                CancellationToken cancellationToken) =>
            {
                if (await queries.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false) is null)
                {
                    return Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No canonical opportunity '{opportunityId}' is recorded.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                var growth = await financials
                    .GetYearOverYearGrowthAsync(opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(growth);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityYearOverYearGrowth")
            .WithSummary(
                "Reads year-over-year growth for every comparable reported period of one opportunity. " +
                "Requires the Opportunity.Read capability.");

        return app;
    }
}
