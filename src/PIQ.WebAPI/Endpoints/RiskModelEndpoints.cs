using System.Security.Claims;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;
using PIQ.WebAPI.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The statistical surfaces of <c>WAVE-3.1</c> and <c>WAVE-3.2</c> (<c>WI-0140</c> … <c>WI-0147</c>): the risk model fitted
/// over recorded windows, the recorded analogue search of one opportunity, and the MOIF weight proposal the calibration
/// loop records. The handlers validate their inputs, delegate to the application services and translate a missing
/// opportunity into <c>404</c>; no arithmetic lives here.
/// </summary>
public static class RiskModelEndpoints
{
    /// <summary>Maps <c>/api/analytics/risk-model</c>, <c>/api/analytics/moif/calibration</c> and the analogue route.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is null.</exception>
    public static WebApplication MapPiqRiskModelEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var analytics = app.MapGroup("/api/analytics").WithTags("Statistical Model");

        analytics.MapGet("/risk-model", async (
                string? ids,
                int? window,
                int? horizon,
                IRiskModelService service,
                CancellationToken cancellationToken) =>
            {
                if (!CohortQuery.TryParse(ids, out var cohort, out var reason))
                {
                    return CohortQuery.Problem(reason!);
                }

                var windowSessions = window ?? ModelTrainingSetBuilder.DefaultWindowSessions;
                var horizonSessions = horizon ?? ModelTrainingSetBuilder.DefaultHorizonSessions;

                if (ModelTrainingSetBuilder.Validate(windowSessions, horizonSessions) is { } invalid)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>(StringComparer.Ordinal)
                        {
                            ["window"] = [invalid],
                        });
                }

                var model = await service
                    .GetAsync(cohort, windowSessions, horizonSessions, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.RiskExecute)
            .WithName("GetRecordedRiskModel")
            .WithSummary(
                "Fits the platform's own linear model over a cohort's recorded windows and serves it with its error. 'ids' " +
                "is a comma-separated list of 2 to 10 distinct opportunity identifiers; 'window' (default 20, 5..120) is " +
                "the recorded sessions each row measures, 'horizon' (default 10, 2..60) the sessions after them the row is " +
                "measured against. The response names the coverage the platform held, the time-ordered split (the " +
                "hold-out starts after every training row's outcome ends, with the overlapping rows embargoed rather " +
                "than shuffled), the coefficients in the standardisation they were fitted in, the hold-out mean " +
                "absolute and root mean squared error against the always-predict-the-mean baseline, the hold-out in " +
                "bands ordered by the model's own estimate, and one estimate per member's latest window with the " +
                "hold-out error beside it. An estimate is the platform's prediction of forward volatility — a risk " +
                "quantity with a stated error — never a price target, a rating or a recommendation. Too few recorded " +
                "rows is a named absence with its counts, not a model with a small sample. Requires the Risk.Execute " +
                "capability.");

        analytics.MapPost("/moif/calibration", async (
                string? ids,
                IMoifCalibrationService service,
                ClaimsPrincipal caller,
                CancellationToken cancellationToken) =>
            {
                if (!CohortQuery.TryParse(ids, out var cohort, out var reason))
                {
                    return CohortQuery.Problem(reason!);
                }

                var calibration = await service
                    .ProposeAsync(cohort, caller.ToSecurityPrincipal().Name, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(calibration);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute, PiqCapabilities.ThesisModify)
            .WithName("ProposeMoifWeightCalibration")
            .WithSummary(
                "Runs the calibration loop over a cohort and records what it proposes. Each recorded outcome pair is a " +
                "stored assessment's seven sub-scores beside the forecast accuracy the record now shows for that " +
                "opportunity; the loop moves at most two points of weight from the dimension the outcomes separate " +
                "least to the one they separate most, keeps every weight inside its band and the seven summing to one, " +
                "and names the version it would create (such as MOIF-W2) beside the version in force. It records the " +
                "proposal as a Digital Investment Memory lesson under the symbol MOIF-WEIGHTS and applies nothing: no " +
                "stored score, sub-score or assessment changes, and the weights in force change only by a reviewed " +
                "contract version. Fewer than 8 recorded outcome pairs, or a coefficient spread too small to separate " +
                "the dimensions, is a refusal with its counts. Needs Analytics.Execute and Thesis.Modify: it computes " +
                "a scoring proposal and writes the lesson that records it.");

        app.MapGet("/api/opportunities/{opportunityId:guid}/analogues", async (
                Guid opportunityId,
                int? window,
                int? horizon,
                int? count,
                IRiskModelService service,
                CancellationToken cancellationToken) =>
            {
                var windowSessions = window ?? ModelTrainingSetBuilder.DefaultWindowSessions;
                var horizonSessions = horizon ?? ModelTrainingSetBuilder.DefaultHorizonSessions;

                if (ModelTrainingSetBuilder.Validate(windowSessions, horizonSessions) is { } invalid)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>(StringComparer.Ordinal)
                        {
                            ["window"] = [invalid],
                        });
                }

                var analogues = await service
                    .GetAnaloguesAsync(
                        opportunityId,
                        windowSessions,
                        horizonSessions,
                        count ?? AnalogueDiscovery.DefaultNeighbours,
                        cancellationToken)
                    .ConfigureAwait(false);

                return analogues is null
                    ? OpportunityNotFound(opportunityId)
                    : Results.Ok(analogues);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("GetRecordedAnalogues")
            .WithSummary(
                "Searches one opportunity's recorded history for earlier windows whose path resembles its most recent " +
                "one, and reports what the record shows happened in the sessions after each. 'window' (default 20, " +
                "5..120) is the sessions each window spans, 'horizon' (default 10, 2..60) the sessions of recorded " +
                "outcome after it, and 'count' (default 5, 1..10) how many neighbours to report. A candidate must end " +
                "before the asked-about window begins and must have its whole outcome recorded, so the search never " +
                "compares a window with itself or with its own neighbours. Similarity is the root-mean-square " +
                "difference of the two re-based paths, so the comparison is about shape rather than price level. This " +
                "describes the record and is not a forecast: no field here is a direction, a target or a " +
                "recommendation. Requires the Analytics.Execute capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
