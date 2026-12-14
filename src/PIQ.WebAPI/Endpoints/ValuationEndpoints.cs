using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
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

        valuation.MapGet("/assumptions", async (
                Guid opportunityId,
                int? version,
                IValuationAssumptionService service,
                CancellationToken cancellationToken) =>
            {
                var model = await service.GetAsync(opportunityId, version, cancellationToken).ConfigureAwait(false);
                return model is null ? OpportunityNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetValuationAssumptions")
            .WithSummary(
                "Reads the analyst's authored parameters for one opportunity — the current version of the set (horizon, " +
                "terminal growth, margin of safety, preferred equity, intangibles, the three method weights, the three " +
                "scenarios and the authored peer references) and every version's audit line — or the named absence when " +
                "none is recorded. 'version' serves that version instead of the current one, so a superseded set stays " +
                "readable. The platform states none of these numbers itself. Requires the Opportunity.Read capability.");

        valuation.MapPost("/assumptions", async (
                Guid opportunityId,
                ValuationAssumptionDraft? draft,
                HttpContext http,
                IValuationAssumptionService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .AuthorAsync(opportunityId, draft, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode switch
                {
                    201 => Results.Json(result.Set, statusCode: StatusCodes.Status201Created),
                    400 => Refused(result),
                    404 => OpportunityNotFound(opportunityId),
                    _ => Results.Problem(
                        title: "The version was not recorded",
                        detail: result.Problem,
                        statusCode: result.StatusCode),
                };
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("AuthorValuationAssumptions")
            .WithSummary(
                "Authors the next version of the analyst's parameters. A first write records version 1; a later one " +
                "records version N+1 and supersedes the current version, which stays readable. Every parameter is " +
                "required and a blank one is refused with 400 naming it; the three probabilities must sum to 1 and so " +
                "must the three method weights (400 naming the sum); a horizon that is not positive, a discount rate not " +
                "strictly above the terminal growth rate and a probability outside (0, 1] each answer with their own " +
                "reason; the version records the principal and the reason. Requires the Thesis.Modify capability.");

        valuation.MapPost("/assessment", async (
                Guid opportunityId,
                ValuationAssessmentDraft? draft,
                HttpContext http,
                IValuationAssessmentService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecordAsync(opportunityId, draft, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode switch
                {
                    201 => Results.Json(result.Assessment, statusCode: StatusCodes.Status201Created),
                    400 => Refusal(result.Problem),
                    404 => OpportunityNotFound(opportunityId),
                    _ => Results.Problem(
                        title: "The assessment was not recorded",
                        detail: result.Problem,
                        statusCode: result.StatusCode),
                };
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("RecordValuationAssessment")
            .WithSummary(
                "Computes PIQ 09 §4's spectrum from the current authored assumption set — the four methods per scenario, each " +
                "scenario's composite over the authored method weights with the count and the weighted share it used, the " +
                "probability-weighted value, the dispersion, the range and the base-case disagreement, with the liquidation " +
                "floor beside the spectrum and outside the arithmetic — and records it as one immutable row naming the " +
                "assumption-set version and the evidence fingerprint. It moves no score, creates no expectation and recommends " +
                "nothing. A rationale is required (400); an opportunity with no current set answers 409 naming that fact rather " +
                "than recording an assessment over defaults. Requires the Analytics.Execute capability.");

        valuation.MapGet("/", async (
                Guid opportunityId,
                IValuationAssessmentService service,
                CancellationToken cancellationToken) =>
            {
                var model = await service.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);
                return model is null ? OpportunityNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetValuationAssessment")
            .WithSummary(
                "Reads the latest recorded assessment for one opportunity — the scenario composites, the weighted value, the " +
                "dispersion, the range, the base-case disagreement, the liquidation floor, the recorded per-method detail, the " +
                "assumption-set version and fingerprint, the evidence fingerprint, the rationale and the author — together with " +
                "PIQ 09 §5.4's buy arithmetic derived from it: the maximum price at the weighted value and at each scenario, the " +
                "margin the assessment's own set authored, the last recorded close, and the distance between them served as a " +
                "distance with its direction as a word. The answer carries the disclosure sentence, and nothing in it is a target, " +
                "a rating or a recommendation. A recorded assessment is never rewritten: a re-run records another row. Requires " +
                "the Opportunity.Read capability.");

        valuation.MapPost("/plan", async (
                Guid opportunityId,
                ValuationExecutionPlanDraft? draft,
                HttpContext http,
                IValuationExecutionPlanService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecordAsync(opportunityId, draft, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result.StatusCode switch
                {
                    201 => Results.Json(result.Plan, statusCode: StatusCodes.Status201Created),
                    400 => PlanRefused(result),
                    404 => OpportunityNotFound(opportunityId),
                    _ => Results.Problem(
                        title: "The plan was not recorded",
                        detail: result.Problem,
                        statusCode: result.StatusCode),
                };
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("RecordValuationPlan")
            .WithSummary(
                "Records PIQ 09 §5.5's staged plan as one immutable row naming the recorded assessment it was built from: a " +
                "tranche ladder (allocation percent at a price level, with the discount off the weighted value it was authored " +
                "as) or an instalment schedule (amount, cadence, count). The ladder's allocations must sum to 100% and its prices " +
                "must be positive and strictly descending; a price that is not the recorded weighted value less its stated " +
                "discount is refused naming the rung; a cadence must be one of the named values and a count positive. The row " +
                "states, as a field, that the platform places no order, holds no position and simulates no fill, and it names the " +
                "close it used so a later session cannot silently re-price it. Requires the Thesis.Modify capability.");

        valuation.MapGet("/plan", async (
                Guid opportunityId,
                IValuationExecutionPlanService service,
                CancellationToken cancellationToken) =>
            {
                var model = await service.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);
                return model is null ? OpportunityNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetValuationPlan")
            .WithSummary(
                "Reads the latest recorded staged plan for one opportunity — the shape, the ladder or the instalment terms, the " +
                "assessment, set version, weighted value, margin and last close it named, its author and instant — with the " +
                "not-an-order statement and the note that nothing executes it; or the named absence saying why none is " +
                "recorded. A recorded plan is never edited: a re-thought plan is another row. Requires the Opportunity.Read " +
                "capability.");

        // WAVE-4.11 (WI-0262): the cross-company board — one row per tracked ticker, in one payload, with every cell a number or
        // its named absence. Opportunity.Read; no provider, no write.
        app.MapGet("/api/valuation/board", async (
                IValuationBoardService service,
                CancellationToken cancellationToken) =>
            {
                var board = await service.GetAsync(cancellationToken).ConfigureAwait(false);
                return Results.Ok(board);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithTags("Valuation")
            .WithName("GetValuationBoard")
            .WithSummary(
                "Reads the valuation board: one row per tracked ticker carrying the sample workbook's columns in its order — the " +
                "reference close, the company's own multiple, the peer median and its count, the peer, discounted-cash-flow, " +
                "dividend-discount and floor values, the bear/base/bull composites, the weighted value, the authored margin, the " +
                "maximum entry price, the required price change — plus the technical context (the distance from the 50- and " +
                "200-session means, the 14-session index, the cup-and-handle state) and the recorded tranche tiers. Every cell is " +
                "a number or the named absence that stands in its place; the board computes nothing the platform did not serve " +
                "except the two derived cells the workbook itself states. Requires the Opportunity.Read capability.");

        // WAVE-4.12 (WI-0264): the recorded assessment as the sample workbook's six sections, exported as CSV — the path the
        // decision accepts, so the runtime gains no spreadsheet dependency. Opportunity.Read; no provider, no write.
        valuation.MapGet("/export", async (
                Guid opportunityId,
                IValuationWorkbookService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.BuildAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return result.StatusCode switch
                {
                    201 => Results.File(
                        System.Text.Encoding.UTF8.GetBytes(ValuationWorkbookCsv.Write(result.Workbook!)),
                        "text/csv",
                        result.Workbook!.FileName),
                    404 => OpportunityNotFound(opportunityId),
                    _ => Results.Problem(
                        title: "The workbook was not exported",
                        detail: result.Problem,
                        statusCode: result.StatusCode),
                };
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ExportValuationWorkbook")
            .WithSummary(
                "Exports the recorded assessment as the sample workbook's six sections — summary, inputs, peers, scenarios, " +
                "calculations and sources — as comma-separated text. Every value is the platform's: the summary carries the " +
                "recorded weighted value, the authored margin and the maximum entry price; the inputs carry their provenance " +
                "and as-of dates; the peers carry their sources and caveats; the scenarios carry the authored set and state " +
                "the probability and weight sums, refusing when they do not hold; the calculations show each method's value " +
                "and weight per scenario; and the sources name the assessment, the set version, both fingerprints and the " +
                "external figure. The same assessment exports the same bytes. Requires the Opportunity.Read capability.");

        return app;
    }

    private static IResult PlanRefused(ValuationExecutionPlanResult result) =>
        Results.ValidationProblem(
            result.Refusals
                .GroupBy(refusal => refusal.Parameter, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(refusal => refusal.Reason).ToArray(),
                    StringComparer.Ordinal),
            detail: result.Problem,
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Refusal(string? problem) =>
        Results.ValidationProblem(
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["rationale"] = [problem ?? "The assessment was refused."],
            },
            detail: problem,
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Refused(ValuationAssumptionResult result) =>
        Results.ValidationProblem(
            result.Refusals
                .GroupBy(refusal => refusal.Parameter, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(refusal => refusal.Reason).ToArray(),
                    StringComparer.Ordinal),
            detail: result.Problem,
            statusCode: StatusCodes.Status400BadRequest);

    private static string Actor(HttpContext http) => http.User.ToSecurityPrincipal().Name;

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
