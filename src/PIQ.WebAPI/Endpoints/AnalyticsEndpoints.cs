using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The composite intelligence surface (WI-0025): read what an opportunity scores, score it live without persisting,
/// and record an assessment. Handlers project the application models and translate a missing opportunity into
/// <c>404</c>; the arithmetic lives in the domain and is never repeated here.
/// </summary>
public static class AnalyticsEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/metrics</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqAnalyticsEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var metrics = app.MapGroup("/api/opportunities/{opportunityId:guid}/metrics")
            .WithTags("Analytics");

        metrics.MapGet("/", async (
                Guid opportunityId,
                IOpportunityMetricsService service,
                CancellationToken cancellationToken) =>
            {
                var state = await service.GetStateAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return state is null ? OpportunityNotFound(opportunityId) : Results.Ok(state);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityMetrics")
            .WithSummary(
                "Reads the stored composite scores for an opportunity and the most recent assessment that explains " +
                "them. Requires the Opportunity.Read capability.");

        metrics.MapGet("/dimensions", async (
                Guid opportunityId,
                IOpportunityMetricsService service,
                CancellationToken cancellationToken) =>
            {
                var scorecard = await service.ScoreAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return scorecard is null ? OpportunityNotFound(opportunityId) : Results.Ok(scorecard);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ScoreOpportunityDimensions")
            .WithSummary(
                "Scores the seven MOIF dimensions and the composite from the recorded facts as they stand now, " +
                "without persisting anything. Requires the Opportunity.Read capability.");

        metrics.MapPost("/assessments", async (
                Guid opportunityId,
                IOpportunityMetricsService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .AssessAsync(opportunityId, OpportunityScoreAdjustment.None, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome == MetricsAssessmentOutcome.NotFound
                    ? OpportunityNotFound(opportunityId)
                    : Results.Ok(result.Assessment);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("AssessOpportunityMetrics")
            .WithSummary(
                "Computes the composite intelligence scores from the recorded evidence, stores them on the " +
                "opportunity and records the assessment with its evidence fingerprint. Requires the " +
                "Analytics.Execute capability.");

        metrics.MapGet("/assessments", async (
                Guid opportunityId,
                int? take,
                IOpportunityMetricsService service,
                CancellationToken cancellationToken) =>
            {
                var history = await service
                    .GetHistoryAsync(opportunityId, take ?? 10, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(history);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetOpportunityMetricsHistory")
            .WithSummary(
                "Reads the recorded composite assessments of an opportunity, newest first. Requires the " +
                "Opportunity.Read capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
