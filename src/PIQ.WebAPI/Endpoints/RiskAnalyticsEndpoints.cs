using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The recorded portfolio-risk read surface (<c>WI-0132</c>, <c>WI-0133</c>): the correlation matrix and the sector
/// concentration of a cohort the caller names by opportunity id. Both handlers validate the cohort, delegate to the
/// application services and carry the platform's arithmetic. Nothing is computed here.
/// </summary>
public static class RiskAnalyticsEndpoints
{
    /// <summary>Maps <c>/api/analytics/correlation</c> and <c>/api/analytics/sector-concentration</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqRiskAnalyticsEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var risk = app.MapGroup("/api/analytics").WithTags("Risk Analytics");

        risk.MapGet("/correlation", async (
                string? ids,
                ICorrelationService service,
                CancellationToken cancellationToken) =>
            {
                if (!TryParseCohort(ids, out var cohort, out var reason))
                {
                    return CohortProblem(reason!);
                }

                var matrix = await service
                    .GetAsync(cohort, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(matrix);
            })
            .RequireAuthorization(PiqCapabilities.RiskExecute)
            .WithName("GetRecordedCorrelationMatrix")
            .WithSummary(
                "Computes the platform's correlation matrix over a cohort of recorded opportunities. 'ids' is a " +
                "comma-separated list of 2 to 10 distinct opportunity identifiers. Each off-diagonal pair is the " +
                "Pearson coefficient over the daily returns of the sessions both series recorded, with the sessions " +
                "used, the aligned window and an evidence fingerprint; a pair that shares fewer than 20 return-bearing " +
                "sessions is absent with a reason rather than zero. An id with no recorded opportunity is reported in " +
                "missingOpportunityIds. The diagonal is not served: it is a definition, not a measurement. Requires the " +
                "Risk.Execute capability.");

        risk.MapGet("/sector-concentration", async (
                string? ids,
                decimal? limit,
                ISectorConcentrationService service,
                CancellationToken cancellationToken) =>
            {
                if (!TryParseCohort(ids, out var cohort, out var reason))
                {
                    return CohortProblem(reason!);
                }

                var concentration = await service
                    .GetAsync(
                        cohort,
                        limit ?? SectorConcentrationCalculator.DefaultLimitPercent,
                        cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(concentration);
            })
            .RequireAuthorization(PiqCapabilities.RiskExecute)
            .WithName("GetRecordedSectorConcentration")
            .WithSummary(
                "Computes the platform's recorded sector concentration over a cohort of recorded opportunities. 'ids' " +
                "is a comma-separated list of 2 to 10 distinct opportunity identifiers; 'limit' is the percentage above " +
                "which a group is reported as a breach (default 25, clamped to 1..100). Members are weighted equally " +
                "because no position or market value is recorded, and the basis is stated in the response. A member " +
                "with no recorded sector is grouped as Unclassified and can breach the limit like any other group. " +
                "Requires the Risk.Execute capability.");

        return app;
    }

    private static bool TryParseCohort(
        string? ids,
        out IReadOnlyList<Guid> cohort,
        out string? reason)
    {
        cohort = [];

        if (string.IsNullOrWhiteSpace(ids))
        {
            reason = "Name the cohort with ids=<guid>,<guid>…; a cohort of at least two recorded opportunities is required.";
            return false;
        }

        var parsed = new List<Guid>();

        foreach (var token in ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Guid.TryParse(token, out var id))
            {
                reason = $"'{token}' is not an opportunity identifier.";
                return false;
            }

            parsed.Add(id);
        }

        var validation = RiskCohort.Validate(parsed);

        if (!validation.IsValid)
        {
            reason = validation.Reason;
            return false;
        }

        cohort = validation.OpportunityIds;
        reason = null;
        return true;
    }

    private static IResult CohortProblem(string reason) =>
        Results.ValidationProblem(
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["ids"] = [reason],
            });
}
