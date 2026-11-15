using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Thesis;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Thesis;

/// <summary>
/// Proves the three gaps `WAVE-1.3` closed in its refinement session: who changed a thesis body (WI-0078), which
/// theses demand a human decision (WI-0076), and that the scheduled recalculation is idempotent so a weekly job
/// cannot bury a contradiction under identical assessments (WI-0075).
/// </summary>
[Trait("Category", "Integration")]
public sealed class ThesisRefinementTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly DateTime EvaluatedAt = new(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public ThesisRefinementTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task SubmittingAThesis_RecordsWhoChangedWhat_AndAnIdenticalSubmissionRecordsNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();

            await theses.SubmitAsync(Draft(opportunityId, "Data-centre demand compounds."), Actor(), CancellationToken.None);

            var thesis = await theses.GetByOpportunityAsync(opportunityId, CancellationToken.None);
            Assert.NotNull(thesis);

            var revisions = await theses.GetRevisionsAsync(thesis!.ThesisId, 20, CancellationToken.None);

            var created = Assert.Single(revisions);
            Assert.Equal(ThesisContentRevisions.CreatedSummary, created.ChangeSummary);
            Assert.Equal(2, created.AssumptionCount);
            Assert.Equal(1, created.RiskCount);
            Assert.Equal(1, created.CatalystCount);
            Assert.Equal("analyst", created.ActorName);

            // The same body resubmitted is not a change: the trail is a history of changes, not of requests.
            await theses.SubmitAsync(Draft(opportunityId, "Data-centre demand compounds."), Actor(), CancellationToken.None);
            Assert.Single(await theses.GetRevisionsAsync(thesis.ThesisId, 20, CancellationToken.None));

            await theses.SubmitAsync(
                Draft(opportunityId, "Data-centre demand compounds for three years."),
                Actor(),
                CancellationToken.None);

            var afterEdit = await theses.GetRevisionsAsync(thesis.ThesisId, 20, CancellationToken.None);

            Assert.Equal(2, afterEdit.Count);
            Assert.Equal(ThesisContentRevisions.StatementSection, afterEdit[0].ChangeSummary);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TheReviewQueue_ListsTheFlaggedThesis_WithItsContradiction()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            Guid thesisId;

            using (var scope = _factory.Services.CreateScope())
            {
                var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
                var health = scope.ServiceProvider.GetRequiredService<IThesisHealthService>();

                var submitted = await theses.SubmitAsync(Draft(opportunityId, "Data-centre demand compounds."), Actor(), CancellationToken.None);
                Assert.NotNull(submitted);
                thesisId = submitted!.ThesisId;

                // A thesis with no contradiction is healthy, so it must not appear in the queue.
                await health.AssessAsync(thesisId, CancellationToken.None);

                var clean = scope.ServiceProvider.GetRequiredService<IThesisReviewService>();
                Assert.DoesNotContain(
                    await clean.GetQueueAsync(200, CancellationToken.None),
                    item => item.ThesisId == thesisId);

                foreach (var assumption in submitted.Assumptions)
                {
                    await theses.RecordAssumptionEvidenceAsync(
                        thesisId,
                        assumption.AssumptionId,
                        AssumptionValidationStatus.Contradicted,
                        20m,
                        EvaluatedAt,
                        CancellationToken.None);
                }

                await health.AssessAsync(thesisId, CancellationToken.None);
            }

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.AnalystUserName,
                PiqWebApplicationFactory.AnalystPassword);

            var response = await client.GetAsync("/api/thesis/review?take=200");

            // The host serializes enums as their names (Program.cs adds JsonStringEnumConverter), so the client has
            // to read them the same way rather than assuming the numeric default.
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());

            var queue = await response.Content.ReadFromJsonAsync<List<ThesisReviewItemModel>>(options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(queue);

            var entry = Assert.Single(queue!, item => item.ThesisId == thesisId);
            Assert.Equal(symbol, entry.Symbol);
            Assert.Equal(opportunityId, entry.OpportunityId);
            Assert.True(entry.RequiresHumanReview);
            Assert.Equal(2, entry.ContradictedCount);
            Assert.Equal(0m, entry.ThesisHealthScore);
            Assert.NotNull(entry.LastHealthAssessmentAt);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task RecalculatingAThesis_WithoutNewEvidence_WritesNoAssessment()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var health = scope.ServiceProvider.GetRequiredService<IThesisHealthService>();
            var repository = scope.ServiceProvider.GetRequiredService<IThesisRepository>();

            var submitted = await theses.SubmitAsync(Draft(opportunityId, "Data-centre demand compounds."), Actor(), CancellationToken.None);
            Assert.NotNull(submitted);

            var firstRun = await health.RecalculateAsync(submitted!.ThesisId, CancellationToken.None);
            Assert.Equal(ThesisRecalculationOutcome.Assessed, firstRun.Outcome);
            Assert.Single(await repository.GetAssessmentsAsync(submitted.ThesisId, 10, CancellationToken.None));

            // The scheduled job runs again with nothing changed: no row, no score movement.
            var secondRun = await health.RecalculateAsync(submitted.ThesisId, CancellationToken.None);
            Assert.Equal(ThesisRecalculationOutcome.Unchanged, secondRun.Outcome);
            Assert.Null(secondRun.Assessment);
            Assert.Single(await repository.GetAssessmentsAsync(submitted.ThesisId, 10, CancellationToken.None));

            // New evidence is a change, so the next run records one.
            await theses.RecordAssumptionEvidenceAsync(
                submitted.ThesisId,
                submitted.Assumptions[0].AssumptionId,
                AssumptionValidationStatus.Contradicted,
                10m,
                EvaluatedAt,
                CancellationToken.None);

            var thirdRun = await health.RecalculateAsync(submitted.ThesisId, CancellationToken.None);

            Assert.Equal(ThesisRecalculationOutcome.Assessed, thirdRun.Outcome);
            Assert.True(thirdRun.Assessment!.ReviewFlagRaised);
            Assert.Equal(2, (await repository.GetAssessmentsAsync(submitted.ThesisId, 10, CancellationToken.None)).Count);

            Assert.Equal(
                ThesisRecalculationOutcome.NotFound,
                (await health.RecalculateAsync(Guid.NewGuid(), CancellationToken.None)).Outcome);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static ThesisActor Actor() => new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "analyst");

    private static ThesisDraft Draft(Guid opportunityId, string statement) =>
        new(
            opportunityId,
            statement,
            70m,
            60m,
            [
                new AssumptionDraft(null, "Data-centre revenue grows faster than 25%.", AssumptionValidationStatus.Validated, 80m, EvaluatedAt),
                new AssumptionDraft(null, "Gross margin expands by at least a point.", AssumptionValidationStatus.Unverified, 60m, null),
            ],
            [
                new RiskFactorDraft("Export controls", "Tightening rules cap the addressable market.", RiskSeverity.High, 40m, "Track the control list."),
            ],
            [
                new CatalystDraft("Accelerated compute launch", "The next platform cycle ships.", new DateTime(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc), CatalystImpact.Positive),
            ]);
}
