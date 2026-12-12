using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The valuation read surface (<c>WAVE-4.1</c>, PIQ 09 §3 and §5): what the record holds for each of the specification's
/// inputs, which methods it supports, and the sector cohort the multiples are taken over. Both routes are reads of
/// recorded facts — neither calls a provider and neither chooses a parameter.
/// </summary>
public static class ValuationEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/valuation</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqValuationEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var valuation = app.MapGroup("/api/opportunities/{opportunityId:guid}/valuation")
            .WithTags("Valuation");

        valuation.MapGet("/inputs", async (
                Guid opportunityId,
                IValuationInputService service,
                CancellationToken cancellationToken) =>
            {
                var model = await service.GetInputsAsync(opportunityId, cancellationToken).ConfigureAwait(false);
                return model is null ? OpportunityNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetValuationInputs")
            .WithSummary(
                "Reads every input PIQ 09's methods read for one opportunity — the trailing-twelve-month statement " +
                "aggregates, the recorded dividends, the derived share count and the last recorded close — each with " +
                "its provenance or the reason it is absent, together with a per-method verdict on whether the record " +
                "supports it. No provider is called and no parameter is chosen: the read measures the record. Requires " +
                "the Opportunity.Read capability.");

        valuation.MapGet("/cohort", async (
                Guid opportunityId,
                string? peers,
                IValuationInputService service,
                CancellationToken cancellationToken) =>
            {
                IReadOnlyList<Guid>? cohort = null;

                if (!string.IsNullOrWhiteSpace(peers))
                {
                    // An explicit cohort is validated by the same rule every other cohort route uses (WI-0132), so two
                    // routes cannot disagree about what a cohort is.
                    if (!CohortQuery.TryParse(peers, out var parsed, out var reason))
                    {
                        return CohortQuery.Problem(reason ?? "The cohort could not be read.");
                    }

                    cohort = parsed;
                }

                var model = await service
                    .GetCohortAsync(opportunityId, cohort, cancellationToken)
                    .ConfigureAwait(false);

                return model is null ? OpportunityNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetValuationCohort")
            .WithSummary(
                "Reads the peer cohort the multiples are taken over: by default the tracked opportunities whose recorded " +
                "sector is the subject's, or the cohort named by 'peers' as a comma-separated list of opportunity " +
                "identifiers. Each peer's trailing-twelve-month P/E and P/S is served, together with the median, its " +
                "count, its exclusions and its range. Below three assessable peers the median is absent with its reason, " +
                "never a two-peer 'median'. The subject is never its own peer. Requires the Opportunity.Read capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
