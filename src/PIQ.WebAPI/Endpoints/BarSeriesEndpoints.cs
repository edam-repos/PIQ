using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded market-data read surface (<c>WI-0099</c>): the daily bars an opportunity actually has, which the
/// dashboard's quote and volume panel draws and which <c>WAVE-1.18</c>'s candlestick chart will draw from the same
/// route. The handler is a thin projection over <see cref="IOpportunityBarService"/> and translates a missing
/// opportunity into <c>404</c>; no query and no mapping lives here.
/// </summary>
public static class BarSeriesEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/bars</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqBarSeriesEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var bars = app.MapGroup("/api/opportunities/{opportunityId:guid}/bars")
            .WithTags("Market Data");

        bars.MapGet("/", async (
                Guid opportunityId,
                int? take,
                int? window,
                IOpportunityBarService service,
                CancellationToken cancellationToken) =>
            {
                var series = await service
                    .GetAsync(
                        opportunityId,
                        take ?? OpportunityBarService.DefaultPageSize,
                        window ?? MovingAverageWindows.Default,
                        cancellationToken)
                    .ConfigureAwait(false);

                return series is null ? OpportunityNotFound(opportunityId) : Results.Ok(series);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityBars")
            .WithSummary(
                "Reads the recorded daily bars of one opportunity (trading date, open, high, low, close, volume), " +
                "oldest first, limited to the most recent 'take' sessions and reported with the total recorded, " +
                "together with the platform's moving-average series for the named 'window' (MA-50 when omitted, " +
                "clamped to 2..200) and the evidence each point was computed from. An uncomputable point is absent, " +
                "never a zero. An opportunity with no recorded bar answers an empty series with a note, not an " +
                "error. Requires the Opportunity.Read capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
