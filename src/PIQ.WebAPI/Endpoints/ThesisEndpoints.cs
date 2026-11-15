using PIQ.Application.Thesis;
using PIQ.Domain.Analytics;
using PIQ.Domain.Security;
using PIQ.WebAPI.Contracts;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The thesis management surface (WI-0021 … WI-0023): read the living thesis, submit it, move it through its
/// lifecycle, record assumption evidence and recompute its health. Handlers translate the domain's two refusals
/// — an invalid submission (<c>400</c>) and a move the sequence forbids (<c>409</c>) — and do nothing else.
/// </summary>
public static class ThesisEndpoints
{
    /// <summary>Maps <c>/api/thesis</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqThesisEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var thesis = app.MapGroup("/api/thesis").WithTags("Thesis");

        thesis.MapGet("/{opportunityId:guid}", async (
                Guid opportunityId,
                IThesisService service,
                CancellationToken cancellationToken) =>
            {
                var model = await service.GetByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return model is null ? ThesisNotFound(opportunityId) : Results.Ok(model);
            })
            .RequireAuthorization(PiqCapabilities.ThesisRead)
            .WithName("GetThesis")
            .WithSummary(
                "Reads the living investment thesis for an opportunity, with its assumptions, risks, catalysts, " +
                "audit trail and latest health assessment. Requires the Thesis.Read capability.");

        thesis.MapPost("/", async (
                ThesisSubmissionRequest request,
                IThesisService service,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                ArgumentNullException.ThrowIfNull(request);

                var principal = context.User.ToSecurityPrincipal();
                var actor = new ThesisActor(principal.PrincipalId, principal.Name);

                var draft = new ThesisDraft(
                    request.OpportunityId,
                    request.ThesisStatement,
                    request.ConfidenceScore,
                    request.PredictabilityScore,
                    (request.Assumptions ?? []).Select(assumption => new AssumptionDraft(
                        assumption.AssumptionId,
                        assumption.Statement,
                        assumption.ValidationStatus,
                        assumption.ConfidenceScore,
                        assumption.LastEvaluatedDate)).ToArray(),
                    (request.Risks ?? []).Select(risk => new RiskFactorDraft(
                        risk.Name,
                        risk.Description,
                        risk.Severity,
                        risk.ProbabilityPercent,
                        risk.Mitigation)).ToArray(),
                    (request.Catalysts ?? []).Select(catalyst => new CatalystDraft(
                        catalyst.Name,
                        catalyst.Description,
                        catalyst.ExpectedDate,
                        catalyst.PotentialImpact)).ToArray());

                try
                {
                    var model = await service.SubmitAsync(draft, actor, cancellationToken).ConfigureAwait(false);

                    return model is null ? ThesisNotFound(request.OpportunityId) : Results.Ok(model);
                }
                catch (ThesisValidationException exception)
                {
                    return InvalidSubmission(exception);
                }
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("SubmitThesis")
            .WithSummary(
                "Submits a complete thesis: rationale, assumptions, risks and catalysts. The change is recorded " +
                "against the authenticated principal. Requires the Thesis.Modify capability.");

        thesis.MapGet("/review", async (
                int? take,
                IThesisReviewService reviews,
                CancellationToken cancellationToken) =>
            {
                var queue = await reviews
                    .GetQueueAsync(take ?? 50, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(queue);
            })
            .RequireAuthorization(PiqCapabilities.ThesisRead)
            .WithName("GetThesisReviewQueue")
            .WithSummary(
                "Lists the theses whose recorded assessment demands a human decision, worst health score first. " +
                "Requires the Thesis.Read capability.");

        thesis.MapGet("/{thesisId:guid}/revisions", async (
                Guid thesisId,
                int? take,
                IThesisService service,
                CancellationToken cancellationToken) =>
            {
                var revisions = await service
                    .GetRevisionsAsync(thesisId, take ?? 20, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(revisions);
            })
            .RequireAuthorization(PiqCapabilities.ThesisRead)
            .WithName("GetThesisContentRevisions")
            .WithSummary(
                "Reads the recorded content revisions of a thesis: who changed which sections, and when. Requires " +
                "the Thesis.Read capability.");

        thesis.MapGet("/{thesisId:guid}/history", async (
                Guid thesisId,
                IThesisLifecycleService lifecycle,
                CancellationToken cancellationToken) =>
            {
                var history = await lifecycle.GetHistoryAsync(thesisId, cancellationToken).ConfigureAwait(false);

                return Results.Ok(history);
            })
            .RequireAuthorization(PiqCapabilities.ThesisRead)
            .WithName("GetThesisHistory")
            .WithSummary(
                "Reads the recorded lifecycle transitions of a thesis. Requires the Thesis.Read capability.");

        thesis.MapPost("/{thesisId:guid}/transitions", async (
                Guid thesisId,
                ThesisTransitionRequest request,
                IThesisLifecycleService lifecycle,
                HttpContext context,
                CancellationToken cancellationToken) =>
            {
                ArgumentNullException.ThrowIfNull(request);

                var principal = context.User.ToSecurityPrincipal();
                var actor = new ThesisActor(principal.PrincipalId, principal.Name);

                try
                {
                    var model = await lifecycle
                        .TransitionAsync(thesisId, request.TargetState, request.Reason, actor, cancellationToken)
                        .ConfigureAwait(false);

                    return model is null ? ThesisNotFound(thesisId) : Results.Ok(model);
                }
                catch (ThesisLifecycleException exception)
                {
                    return Results.Problem(
                        title: "Transition not allowed",
                        detail: exception.Message,
                        statusCode: StatusCodes.Status409Conflict);
                }
                catch (ThesisValidationException exception)
                {
                    return InvalidSubmission(exception);
                }
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("TransitionThesis")
            .WithSummary(
                "Moves a thesis to a new lifecycle state and records who, when, from, to and why. Requires the " +
                "Thesis.Modify capability.");

        thesis.MapPost("/{thesisId:guid}/assumptions/evidence", async (
                Guid thesisId,
                AssumptionEvidenceRequest request,
                IThesisService service,
                CancellationToken cancellationToken) =>
            {
                ArgumentNullException.ThrowIfNull(request);

                try
                {
                    var model = await service
                        .RecordAssumptionEvidenceAsync(
                            thesisId,
                            request.AssumptionId,
                            request.ValidationStatus,
                            request.ConfidenceScore,
                            request.EvaluatedAt ?? DateTime.UtcNow,
                            cancellationToken)
                        .ConfigureAwait(false);

                    return model is null ? ThesisNotFound(thesisId) : Results.Ok(model);
                }
                catch (ThesisValidationException exception)
                {
                    return InvalidSubmission(exception);
                }
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("RecordAssumptionEvidence")
            .WithSummary(
                "Records the outcome of evaluating one assumption against new evidence. Requires the " +
                "Thesis.Modify capability.");

        thesis.MapPost("/{thesisId:guid}/assessments", async (
                Guid thesisId,
                IThesisHealthService health,
                CancellationToken cancellationToken) =>
            {
                var assessment = await health
                    .AssessAsync(thesisId, cancellationToken)
                    .ConfigureAwait(false);

                return assessment is null ? ThesisNotFound(thesisId) : Results.Ok(assessment);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("AssessThesisHealth")
            .WithSummary(
                "Recomputes the thesis health score from recorded evidence and records the assessment, flagging " +
                "the thesis for human review when assumption evidence contradicts it. Requires the " +
                "Analytics.Execute capability.");

        thesis.MapGet("/{thesisId:guid}/assessments", async (
                Guid thesisId,
                int? take,
                IThesisHealthService health,
                CancellationToken cancellationToken) =>
            {
                var history = await health
                    .GetHistoryAsync(thesisId, take ?? 10, cancellationToken)
                    .ConfigureAwait(false);

                return Results.Ok(history);
            })
            .RequireAuthorization(PiqCapabilities.ThesisRead)
            .WithName("GetThesisHealthHistory")
            .WithSummary(
                "Reads the health assessment history of a thesis. Requires the Thesis.Read capability.");

        return app;
    }

    private static IResult ThesisNotFound(Guid identifier) =>
        Results.Problem(
            title: "Thesis not found",
            detail: $"No investment thesis is recorded for '{identifier}'.",
            statusCode: StatusCodes.Status404NotFound);

    private static IResult InvalidSubmission(ThesisValidationException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return Results.Problem(
            title: "Thesis submission is invalid",
            detail: exception.Message,
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?>
            {
                ["violations"] = exception.Violations,
            });
    }
}
