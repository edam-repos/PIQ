using PIQ.Application.Analytics;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The expectation-governance surface (WI-0026): read what an opportunity's recorded expectations say, preview the
/// scenarios they imply without persisting anything, and record an assessment. Handlers project the application
/// models and translate a missing opportunity into <c>404</c>; the arithmetic lives in the domain and is never
/// repeated here.
/// </summary>
public static class ExpectationEndpoints
{
    /// <summary>Maps <c>/api/opportunities/{opportunityId}/expectations</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqExpectationEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var expectations = app.MapGroup("/api/opportunities/{opportunityId:guid}/expectations")
            .WithTags("Expectations");

        expectations.MapGet("/", async (
                Guid opportunityId,
                IExpectationGovernanceService service,
                CancellationToken cancellationToken) =>
            {
                var state = await service.GetStateAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return state is null ? OpportunityNotFound(opportunityId) : Results.Ok(state);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetExpectationGovernanceState")
            .WithSummary(
                "Reads the expectations recorded for an opportunity, the stored confidence and predictability " +
                "scores, and the latest recorded scenario assessment. Requires the Opportunity.Read capability.");

        expectations.MapGet("/scenarios", async (
                Guid opportunityId,
                IExpectationGovernanceService service,
                CancellationToken cancellationToken) =>
            {
                var preview = await service.PreviewAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return preview is null ? OpportunityNotFound(opportunityId) : Results.Ok(preview);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("PreviewExpectationScenarios")
            .WithSummary(
                "Derives the bear, base and bull scenarios the recorded expectations imply as they stand now, " +
                "without persisting anything. Requires the Opportunity.Read capability.");

        expectations.MapPost("/assessments", async (
                Guid opportunityId,
                IExpectationGovernanceService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.AssessAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                return result.Outcome == ExpectationAssessmentOutcome.NotFound
                    ? OpportunityNotFound(opportunityId)
                    : Results.Ok(result.Assessment);
            })
            .RequireAuthorization(PiqCapabilities.AnalyticsExecute)
            .WithName("AssessExpectationScenarios")
            .WithSummary(
                "Derives the scenarios from the recorded expectations, records the assessment with its evidence " +
                "fingerprint and leaves the composite scores untouched. Requires the Analytics.Execute capability.");

        expectations.MapPost("/", async (
                Guid opportunityId,
                ExpectationSubmissionRequest request,
                IExpectationService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .SubmitAsync(opportunityId, request, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome switch
                {
                    ExpectationSubmissionOutcome.Recorded => Results.Created(
                        $"/api/opportunities/{opportunityId}/expectations",
                        result.Expectation),

                    // A repeat of an unresolved expectation is answered with the row that holds it, not with an error:
                    // the caller asked for a state of the record, and that state already exists.
                    ExpectationSubmissionOutcome.AlreadyRecorded => Results.Ok(result.Expectation),

                    ExpectationSubmissionOutcome.NotFound => OpportunityNotFound(opportunityId),

                    _ => Results.Problem(
                        title: "Expectation refused",
                        detail: result.Reason,
                        statusCode: StatusCodes.Status400BadRequest),
                };
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("SubmitExpectation")
            .WithSummary(
                "Records one expectation against an opportunity: the measure and the value, with the recorded instant " +
                "and the open status supplied by the platform. A submission that repeats an unresolved expectation " +
                "already on file is answered with that row and writes nothing, because the governance analysis " +
                "centres its scenarios on the mean of the recorded values. Requires the Thesis.Modify capability: " +
                "an expectation is the yardstick the thesis is later measured against.");

        expectations.MapPost("/{expectationId:guid}/outcome", async (
                Guid opportunityId,
                Guid expectationId,
                ExpectationOutcomeRequest request,
                IExpectationService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RecordOutcomeAsync(opportunityId, expectationId, request, cancellationToken)
                    .ConfigureAwait(false);

                return result.Outcome switch
                {
                    ExpectationOutcomeDecision.Recorded => Results.Created(
                        $"/api/opportunities/{opportunityId}/expectations",
                        result.Expectation),

                    ExpectationOutcomeDecision.AlreadyRecorded => Results.Ok(result.Expectation),

                    // A different outcome is refused rather than overwritten: the row is history, and there is no
                    // correction trail to write a replacement into yet.
                    ExpectationOutcomeDecision.AlreadyResolved => Results.Problem(
                        title: "Expectation already resolved",
                        detail: result.Reason,
                        statusCode: StatusCodes.Status409Conflict),

                    _ => OpportunityNotFound(opportunityId),
                };
            })
            .RequireAuthorization(PiqCapabilities.ThesisModify)
            .WithName("RecordExpectationOutcome")
            .WithSummary(
                "Records what actually happened to one recorded expectation: the realised value, from which the " +
                "variance and the resolved status follow. The status names the direction of the value (Exceeded, " +
                "Missed, Realized), not whether the outcome was good. A repeat of the same value is a no-op and a " +
                "different value is refused with 409. Requires the Thesis.Modify capability.");

        return app;
    }

    private static IResult OpportunityNotFound(Guid opportunityId) =>
        Results.Problem(
            title: "Opportunity not found",
            detail: $"No opportunity is recorded with identifier '{opportunityId}'.",
            statusCode: StatusCodes.Status404NotFound);
}
