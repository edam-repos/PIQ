using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded backtest read surface (<c>WI-0130</c>): the platform evaluates a named rule set over the bars it recorded
/// for one opportunity and serves the result. The handler validates the rule set, delegates to
/// <see cref="IBacktestService"/> and translates a missing opportunity into <c>404</c>; no arithmetic lives here.
/// </summary>
public static class BacktestEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/backtest</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqBacktestEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var backtests = app.MapGroup("/api/opportunities/{opportunityId:guid}/backtest")
            .WithTags("Analytics");

        backtests.MapGet("/", async (
                Guid opportunityId,
                int? fast,
                int? slow,
                IBacktestService service,
                CancellationToken cancellationToken) =>
            {
                var validation = BacktestRuleSet.Validate(
                    fast ?? BacktestRuleSet.Default.FastWindow,
                    slow ?? BacktestRuleSet.Default.SlowWindow);

                if (validation.RuleSet is null)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>(StringComparer.Ordinal)
                        {
                            ["ruleSet"] = [validation.Reason!],
                        });
                }

                var result = await service
                    .GetAsync(opportunityId, validation.RuleSet, cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? OpportunityNotFound(opportunityId) : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("GetOpportunityBacktest")
            .WithSummary(
                "Evaluates a moving-average crossover rule set over the daily bars recorded for one opportunity and " +
                "serves the platform's result: the recorded coverage (first and last session, sessions held, sessions " +
                "that could carry a signal), every trade with the signal session and the next session's recorded open " +
                "it executed at, the closed-trade statistics, and an evidence fingerprint. 'fast' defaults to 20 and " +
                "'slow' to 50, each bounded to 2..200, and the fast window must be shorter than the slow one; an invalid " +
                "rule set answers 400. A signal is never executed at its own session's price and an open trade is " +
                "reported open rather than marked to the final close. The result replays the recorded window and is not " +
                "a forecast. Requires the Analytics.Execute capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
