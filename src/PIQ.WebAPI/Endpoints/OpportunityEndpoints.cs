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
                string? search,
                int? skip,
                int? take,
                bool? includeArchived,
                bool? includeHidden,
                Guid? groupId,
                IOpportunityQueryService service,
                CancellationToken cancellationToken) =>
            {
                // WAVE-3.21 (DEC-146): archived tickers are excluded unless the caller asks for them, and the flag goes
                // into the same filter the count uses.
                var page = await service
                    .ListAsync(
                        new OpportunityQueryFilter(
                            symbol,
                            sector,
                            industry,
                            skip ?? 0,
                            take ?? 100,
                            includeArchived ?? false,
                            includeHidden ?? false,
                            groupId,
                            search),
                        cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(page);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListOpportunities")
            .WithSummary(
                "Lists canonical opportunities, filterable by ticker, sector, industry, archive state, group and free " +
                "text ('search' matches the symbol or the company name, case-insensitively). Requires the " +
                "Opportunity.Read capability.");

        // WAVE-3.19 (DEC-144): the one way a ticker becomes a tracked opportunity. The repository does not create rows;
        // ingestion does, when the request carries an empty identifier, so this route resolves the provider payload and
        // hands it over. The actor travels as the ingestion job id, which is where provenance records it.
        opportunities.MapPost("/", async (
                OnboardOpportunityBody body,
                HttpContext http,
                IOpportunityOnboardingService onboarding,
                CancellationToken cancellationToken) =>
            {
                var symbol = OpportunityOnboardingService.Normalise(body?.Symbol);

                if (!OpportunityOnboardingService.IsPlausible(symbol))
                {
                    return Results.Problem(
                        title: "A ticker symbol is required",
                        detail: "Supply a ticker such as 'AAPL' — letters, digits and '.', '-', '^' or '=' only.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var actor = Actor(http);
                var result = await onboarding.OnboardAsync(symbol, actor, cancellationToken).ConfigureAwait(false);

                return result.Outcome switch
                {
                    OnboardingOutcome.Created => Results.Created(
                        $"/api/opportunities/{result.OpportunityId}", result),
                    // WAVE-3.21 (DEC-146): the symbol existed but was archived — it is restored, not duplicated.
                    OnboardingOutcome.Restored => Results.Ok(result),
                    OnboardingOutcome.AlreadyTracked => Results.Problem(
                        title: "Already tracked",
                        detail: result.Note,
                        statusCode: StatusCodes.Status409Conflict,
                        extensions: new Dictionary<string, object?> { ["opportunityId"] = result.OpportunityId }),
                    OnboardingOutcome.NoProvider => Results.Problem(
                        title: "No market-data provider is configured",
                        detail: result.Note,
                        statusCode: StatusCodes.Status503ServiceUnavailable),
                    // WAVE-6.20 (WI-0347): a provider failure after it answered is an error, not a warning: nothing was kept.
                    OnboardingOutcome.NotRecorded => Results.Problem(
                        title: "The ticker was not added",
                        detail: result.Note,
                        statusCode: StatusCodes.Status502BadGateway),
                    _ => Results.Problem(
                        title: "The provider refused the symbol",
                        detail: result.Note,
                        statusCode: StatusCodes.Status422UnprocessableEntity),
                };
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("OnboardOpportunity")
            .WithSummary(
                "Starts tracking a ticker: resolves it through the configured market-data provider and records it through " +
                "the single ingestion path. Requires the Opportunity.Update capability.");

        // WAVE-3.21 (DEC-146): archiving is the platform's "remove" — the ticker leaves the list and stops being polled
        // while its recorded history stays readable — and restoring brings it back with the same identifier. Both are
        // idempotent: a repeat call answers 200 with the state it found, and only an unknown identifier is a 404.
        opportunities.MapPost("/{opportunityId:guid}/archive", async (
                Guid opportunityId,
                HttpContext http,
                IOpportunityLifecycleService lifecycle,
                CancellationToken cancellationToken) =>
            {
                var state = await lifecycle
                    .ArchiveAsync(opportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return state is null ? OpportunityNotFound(opportunityId) : Results.Ok(state);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("ArchiveOpportunity")
            .WithSummary(
                "Archives a tracked ticker: it leaves the list and stops being polled, and its history stays readable. " +
                "A repeat call is a no-op. Requires the Opportunity.Update capability.");

        opportunities.MapPost("/{opportunityId:guid}/restore", async (
                Guid opportunityId,
                HttpContext http,
                IOpportunityLifecycleService lifecycle,
                CancellationToken cancellationToken) =>
            {
                var state = await lifecycle
                    .RestoreAsync(opportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return state is null ? OpportunityNotFound(opportunityId) : Results.Ok(state);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("RestoreOpportunity")
            .WithSummary(
                "Restores an archived ticker: it returns to the list and is polled again, with the same identifier. " +
                "A repeat call is a no-op. Requires the Opportunity.Update capability.");

        // WAVE-3.28 (DEC-152): years of history for one ticker, read from the provider that declares a backfill capability,
        // one calendar year per call, so a refusal costs one year and each year's rows are reported.
        opportunities.MapPost("/{opportunityId:guid}/backfill", async (
                Guid opportunityId,
                int? years,
                HttpContext http,
                IBarBackfillService backfill,
                CancellationToken cancellationToken) =>
            {
                var requested = years ?? BarBackfillService.DefaultYears;

                if (requested < BarBackfillService.MinimumYears || requested > BarBackfillService.MaximumYears)
                {
                    return Results.Problem(
                        title: "The history span must be between 1 and 10 years.",
                        detail: $"Requested {requested} years; a backfill asks for one calendar year at a time and accepts " +
                                $"{BarBackfillService.MinimumYears} to {BarBackfillService.MaximumYears}.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var result = await backfill
                    .BackfillAsync(opportunityId, requested, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? OpportunityNotFound(opportunityId) : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("BackfillOpportunityHistory")
            .WithSummary(
                "Reads years of daily history for one tracked ticker from the provider that declares a backfill capability, " +
                "one calendar year at a time, and reports the rows each year wrote. A refused year is reported rather than " +
                "failing the others. Requires the Opportunity.Update capability.");
        // WAVE-3.40 (WI-0220, DEC-164): the catalog viewer's two reads. The list enumerates what the catalog recorded for the
        // opportunity; the bytes are served as an attachment, never rendered in the platform's origin.
        opportunities.MapGet("/{opportunityId:guid}/artifacts", async (
                Guid opportunityId,
                HttpContext http,
                IOpportunityRepository opportunitiesRead,
                IContentCatalog catalog,
                CancellationToken cancellationToken) =>
            {
                if (await opportunitiesRead.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false) is null)
                {
                    return OpportunityNotFound(opportunityId);
                }

                var artifacts = await catalog.ListAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return Results.Ok(artifacts
                    .Select(artifact => new OpportunityArtifactModel(
                        artifact.Category.ToString(),
                        artifact.FileName,
                        artifact.ContentType,
                        artifact.SizeBytes,
                        artifact.Sha256,
                        artifact.StoredAt,
                        artifact.CatalogPath))
                    .ToArray());
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListOpportunityArtifacts")
            .WithSummary(
                "Lists the raw artifacts the content catalog recorded for one opportunity — category, file name, media type, size, " +
                "SHA-256, stored instant — newest first. Requires the Opportunity.Read capability.");

        opportunities.MapGet("/{opportunityId:guid}/artifacts/{category}/{fileName}", async (
                Guid opportunityId,
                string category,
                string fileName,
                IOpportunityRepository opportunitiesRead,
                IContentCatalog catalog,
                CancellationToken cancellationToken) =>
            {
                if (!Enum.TryParse<Domain.Content.ContentArtifactCategory>(category, ignoreCase: true, out var artifactCategory))
                {
                    return Results.Problem(
                        title: "Unknown artifact category.",
                        detail: $"'{category}' is not an artifact category.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                if (await opportunitiesRead.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false) is null)
                {
                    return OpportunityNotFound(opportunityId);
                }

                var info = await catalog
                    .GetInfoAsync(opportunityId, artifactCategory, fileName, cancellationToken)
                    .ConfigureAwait(false);

                if (info is null)
                {
                    return Results.Problem(
                        title: "No such artifact.",
                        detail: $"The catalog holds no '{fileName}' in {artifactCategory} for this opportunity.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                var stream = await catalog
                    .OpenReadAsync(opportunityId, artifactCategory, fileName, cancellationToken)
                    .ConfigureAwait(false);

                if (stream is null)
                {
                    return Results.Problem(
                        title: "The artifact payload is missing.",
                        detail: $"The catalog knows '{fileName}' but its bytes could not be opened.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                // Served as an attachment: the platform never renders a vendor's document in its own origin.
                return Results.File(stream, info.ContentType, fileDownloadName: info.FileName);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ReadOpportunityArtifact")
            .WithSummary(
                "Serves one recorded artifact as an attachment with its media type. Requires the Opportunity.Read capability; an " +
                "unknown category or artifact is 404.");
        // WAVE-3.37 (WI-0196, DEC-153): the administrator's erasure act. It exists beside archive and is reachable only with
        // Administration.Manage; the typed ticker is the confirmation, and a mismatch destroys nothing.
        opportunities.MapDelete("/{opportunityId:guid}", async (
                Guid opportunityId,
                string? confirm,
                HttpContext http,
                IOpportunityPurgeService purge,
                CancellationToken cancellationToken) =>
            {
                var result = await purge
                    .PurgeAsync(opportunityId, confirm, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome switch
                {
                    Domain.Interfaces.OpportunityPurgeOutcome.NotFound => OpportunityNotFound(opportunityId),
                    Domain.Interfaces.OpportunityPurgeOutcome.ConfirmationMismatch => Results.Problem(
                        title: "The confirmation does not name the ticker.",
                        detail: $"Type '{result.Symbol}' to confirm the purge; nothing was destroyed.",
                        statusCode: StatusCodes.Status400BadRequest),
                    _ => Results.Ok(result),
                };
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("PurgeOpportunity")
            .WithSummary(
                "Destroys a tracked ticker and everything recorded about it — the relational aggregate by cascade, the search " +
                "projection and the catalog payloads — when the confirmation names the ticker. Irreversible; archive is the " +
                "reversible act (DEC-146). Requires the Administration.Manage capability.");
        // WAVE-3.27 (DEC-151): the hosted group runs no scheduler and onboarding reads only the identity and the bars, so a
        // ticker would stay a bare quote. This route fills its record through the same connectors and the same single
        // ingestion path the scheduled jobs use, one ticker at a time, and reports what each source wrote.
        opportunities.MapPost("/{opportunityId:guid}/refresh", async (
                Guid opportunityId,
                HttpContext http,
                IOpportunityRefreshService refresh,
                CancellationToken cancellationToken) =>
            {
                var result = await refresh
                    .RefreshAsync(opportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? OpportunityNotFound(opportunityId) : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("RefreshOpportunity")
            .WithSummary(
                "Fills a tracked ticker's record from the configured providers: the security profile, the market snapshot, " +
                "90 days of daily bars, the reported statement periods and the segment breakdown, all through the single " +
                "ingestion path. An unconfigured provider is reported rather than assumed. Requires the Opportunity.Update " +
                "capability.");
        // WAVE-3.54 (WI-0237): the tier's remaining calls are a shared resource. The schedule spends them across the tracked tickers in need
        // order, and the plan is readable before anything is spent. Execution is an administrator act: it spends the platform's budget.
        opportunities.MapGet("/fill/schedule", async (
                int? years,
                Guid? groupId,
                IOpportunityFillScheduleService schedule,
                CancellationToken cancellationToken) =>
            Results.Ok(await schedule.PlanAsync(years ?? 5, cancellationToken, groupId).ConfigureAwait(false)))
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("PlanOpportunityFillSchedule")
            .WithSummary(
                "Reads the tier-aware fill schedule — the tracked tickers in need order, which fits the remaining budget, and what is " +
                "deferred and why — without calling a provider. Requires the Opportunity.Read capability.");

        opportunities.MapPost("/fill/schedule", async (
                int? years,
                Guid? groupId,
                HttpContext http,
                IOpportunityFillScheduleService schedule,
                CancellationToken cancellationToken) =>
            Results.Ok(await schedule
                    .RunAsync(Actor(http), years ?? 5, cancellationToken, groupId)
                    .ConfigureAwait(false)))
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("RunOpportunityFillSchedule")
            .WithSummary(
                "Executes the tier-aware fill schedule: fills the tracked tickers the remaining budget reaches, in need order, and reports " +
                "each ticker's rows and refusals. Requires the Administration.Manage capability.");
        // WAVE-3.52 (WI-0235): the plan is readable before it is acted on — what a fill would run, what it would skip as fresh, what it
        // would defer, and what it would cost against the tier in force. It spends nothing: the budgets are read, not drawn.
        opportunities.MapGet("/{opportunityId:guid}/fill/plan", async (
                Guid opportunityId,
                int? years,
                IOpportunityFillService fill,
                CancellationToken cancellationToken) =>
            {
                var plan = await fill
                    .PlanAsync(opportunityId, years ?? 5, cancellationToken)
                    .ConfigureAwait(false);

                return plan is null ? OpportunityNotFound(opportunityId) : Results.Ok(plan);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("PlanOpportunityFill")
            .WithSummary(
                "Reads what a fill would do — the steps it would run, the steps it would skip because the record already holds them, " +
                "the steps the tier's budget cannot pay for, and the calls it would spend — without calling a provider. Requires the " +
                "Opportunity.Read capability.");
        // WAVE-3.51 (WI-0233): a reader asking why a ticker is empty should not have to know which of three actions fills which part.
        // The fill runs the refresh, the history backfill and the filing capture, and reports each step separately so a refusal names
        // its own source instead of hiding inside a summary.
        opportunities.MapPost("/{opportunityId:guid}/fill", async (
                Guid opportunityId,
                int? years,
                HttpContext http,
                IOpportunityFillService fill,
                CancellationToken cancellationToken) =>
            {
                var result = await fill
                    .FillAsync(opportunityId, Actor(http), years ?? 5, cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? OpportunityNotFound(opportunityId) : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("FillOpportunityRecord")
            .WithSummary(
                "Fills whatever a tracked ticker's record is missing — profile, snapshot, recent bars, statements, segments and news, " +
                "then years of history, then the filing index — reporting each step and any refusal. Requires the Opportunity.Update " +
                "capability.");
        // WAVE-3.50 (WI-0231): a filing's items and its SEC address arrive only with the filing index, which the hosted group
        // would otherwise capture once and never again. Re-capturing the last 90 days lets an event row gain the items it
        // covers and a link to the filing, without waiting for a scheduler that the group does not run.
        opportunities.MapPost("/{opportunityId:guid}/refresh/filings", async (
                Guid opportunityId,
                HttpContext http,
                IOpportunityRefreshService refresh,
                CancellationToken cancellationToken) =>
            {
                var result = await refresh
                    .RefreshFilingsAsync(opportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result is null ? OpportunityNotFound(opportunityId) : Results.Ok(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("RefreshOpportunityFilings")
            .WithSummary(
                "Re-captures a tracked ticker's filing index for the last 90 days through the single ingestion path, so a " +
                "recorded filing states the items it covers and carries its SEC address. A provider that serves no filing " +
                "index is reported rather than assumed. Requires the Opportunity.Update capability.");
        opportunities.MapGet("/{opportunityId:guid}", async (
                Guid opportunityId,
                bool? includeHidden,
                Guid? groupId,
                IOpportunityQueryService service,
                CancellationToken cancellationToken) =>
            {
                var detail = await service
                    .GetAsync(opportunityId, cancellationToken, includeHidden ?? false)
                    .ConfigureAwait(false);

                // WAVE-4.13 (WI-0265): the same reason the list would give, so a reader who reached the row by link is told
                // why it is not a page. The harness passes includeHidden=true.
                return detail is null
                    ? Results.Problem(
                        title: "Opportunity not found",
                        detail: $"No visible opportunity '{opportunityId}' is recorded. A row that exists but is not a usable security — no resolved exchange, a symbol that is not a ticker, or the platform fixture — is not served; the gates pass includeHidden=true.",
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

    /// <summary>
    /// The principal a write is attributed to. It reads the platform's canonical projection rather than
    /// <c>User.Identity.Name</c>, because the development token carries its display name as <c>unique_name</c> and the
    /// configured name claim is <c>name</c> — the shortcut resolved to <c>"unknown"</c> and every archive and onboarding
    /// recorded an anonymous actor (<c>WAVE-3.21</c> refinement).
    /// </summary>
    /// <param name="http">Request being served.</param>
    /// <returns>The principal name, or <c>anonymous</c> when the caller is not authenticated.</returns>
    private static string Actor(HttpContext http) => http.User.ToSecurityPrincipal().Name;

    /// <summary>The one 404 an unknown identifier gets, so the lifecycle routes agree with the reads.</summary>
    /// <param name="opportunityId">Identifier that was not found.</param>
    /// <returns>The problem document.</returns>
    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No canonical opportunity '{opportunityId}' is recorded.",
            statusCode: StatusCodes.Status404NotFound);
}

/// <summary>The onboarding request body (<c>WAVE-3.19</c>, <c>DEC-144</c>).</summary>
/// <param name="Symbol">Ticker the analyst wants to track.</param>
internal sealed record OnboardOpportunityBody(string Symbol);
