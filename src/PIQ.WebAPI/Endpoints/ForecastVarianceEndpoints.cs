using System.Security.Claims;
using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The forecasting variance surface (<c>WI-0034</c>): what the recorded forecasts got right, and the learning log that
/// records it. Handlers are thin projections over <see cref="IForecastVarianceService"/>.
/// </summary>
public static class ForecastVarianceEndpoints
{
    /// <summary>Maps the variance routes under <c>/api/opportunities/{opportunityId}/forecast-variance</c>.</summary>
    /// <param name="endpoints">Endpoint route builder to extend.</param>
    /// <returns>The same builder for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoints"/> is null.</exception>
    public static IEndpointRouteBuilder MapPiqForecastVarianceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var variance = endpoints
            .MapGroup("/api/opportunities/{opportunityId:guid}/forecast-variance")
            .WithTags("ForecastVariance");

        variance.MapGet("/", async (
                Guid opportunityId,
                IForecastVarianceService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.AnalyseAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return result is null
                    ? Results.NotFound(new { reason = "No opportunity carries that identity." })
                    : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("AnalyseForecastVariance")
            .WithSummary(
                "Compares the recorded expectations with the recorded outcomes: mean absolute miss, signed bias, realised accuracy and whether the stated confidence was calibrated. Records nothing. Requires Analytics.Execute.");

        variance.MapPost("/calibration", async (
                Guid opportunityId,
                IForecastVarianceService service,
                ClaimsPrincipal caller,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .CalibrateAsync(opportunityId, caller.ToSecurityPrincipal().Name, cancellationToken)
                    .ConfigureAwait(false);

                if (result is null)
                {
                    return Results.NotFound(new { reason = "No opportunity carries that identity." });
                }

                return result.IsRecorded
                    ? Results.Created($"/api/memory/records/{result.MemoryRecordId}", result)
                    : Results.Conflict(new { reason = result.Reason, analysis = result.Analysis });
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("CalibrateForecastVariance")
            .WithSummary(
                "Records the variance analysis as a Digital Investment Memory learning log, with the confidence it would support next time. Answers 409 when nothing recorded can be judged. Requires Analytics.Execute.");
        return endpoints;
    }
}
