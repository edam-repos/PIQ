using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Thesis;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Thesis;

/// <summary>
/// Proves WI-0021 … WI-0023 against the real system of record: a submission adopts the ingestion-created thesis
/// row instead of inserting a second one, an invariant violation writes nothing, every transition is audited in
/// the same unit of work, an illegal move is refused, and contradiction degrades the health score and raises the
/// human-review flag.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ThesisFrameworkTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly DateTime EvaluatedAt = new(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The caller recorded on the content revisions the tests assert.</summary>
    private static readonly ThesisActor Actor = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "analyst");

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public ThesisFrameworkTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task SubmittingAThesis_AdoptsTheIngestionRowAndStoresItsEvidence()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            Guid ingestedThesisId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
                ingestedThesisId = await db.Theses
                    .Where(thesis => EF.Property<Guid>(thesis, "OpportunityId") == opportunityId)
                    .Select(thesis => thesis.ThesisId)
                    .SingleAsync(CancellationToken.None);

                Assert.Equal(ThesisLifecycleState.Created, await db.Theses
                    .Where(thesis => thesis.ThesisId == ingestedThesisId)
                    .Select(thesis => thesis.LifecycleState)
                    .SingleAsync(CancellationToken.None));
            }

            using (var scope = _factory.Services.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IThesisService>();

                var model = await service.SubmitAsync(Draft(opportunityId), Actor, CancellationToken.None);

                Assert.NotNull(model);

                // The submitted thesis is the row ingestion created, not a second one.
                Assert.Equal(ingestedThesisId, model!.ThesisId);
                Assert.Equal(2, model.Assumptions.Count);
                Assert.Single(model.Risks);
                Assert.Single(model.Catalysts);
                Assert.Equal(ThesisLifecycleState.Created, model.LifecycleState);
                Assert.Empty(model.Transitions);
                Assert.Contains(
                    ThesisLifecycleState.Validated,
                    model.AvailableTransitions);
            }

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

                // Exactly one thesis row per opportunity: the submission adopted the ingested row.
                Assert.Equal(
                    1,
                    await db.Theses.CountAsync(
                        thesis => EF.Property<Guid>(thesis, "OpportunityId") == opportunityId,
                        CancellationToken.None));

                Assert.Equal(
                    2,
                    (await db.Theses
                        .Include(thesis => thesis.Assumptions)
                        .SingleAsync(thesis => thesis.ThesisId == ingestedThesisId, CancellationToken.None))
                    .Assumptions
                    .Count);
            }

            using (var scope = _factory.Services.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IThesisService>();
                var byOpportunity = await service.GetByOpportunityAsync(opportunityId, CancellationToken.None);
                var byId = await service.GetByIdAsync(ingestedThesisId, CancellationToken.None);

                Assert.NotNull(byOpportunity);
                Assert.NotNull(byId);
                Assert.Equal(ingestedThesisId, byId!.ThesisId);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnInvalidSubmission_IsRefusedAndWritesNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var repository = scope.ServiceProvider.GetRequiredService<IThesisRepository>();

            var invalid = Draft(opportunityId) with
            {
                ThesisStatement = "   ",
                Assumptions =
                [
                    new AssumptionDraft(null, "   ", "Probably", 140m, null),
                ],
            };

            var exception = await Assert.ThrowsAsync<ThesisValidationException>(
                () => service.SubmitAsync(invalid, Actor, CancellationToken.None));

            Assert.True(exception.Violations.Count >= 3, exception.Message);

            var thesis = await repository.FindByOpportunityAsync(opportunityId, CancellationToken.None);
            Assert.NotNull(thesis);
            Assert.Empty(thesis!.Assumptions);
            Assert.Equal(string.Empty, thesis.ThesisStatement);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task TransitioningAThesis_RecordsWhoWhenFromToAndWhy()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var lifecycle = scope.ServiceProvider.GetRequiredService<IThesisLifecycleService>();

            var submitted = await theses.SubmitAsync(Draft(opportunityId), Actor, CancellationToken.None);
            Assert.NotNull(submitted);

            var actor = new ThesisActor(Guid.NewGuid(), "Development Portfolio Manager");

            var validated = await lifecycle.TransitionAsync(
                submitted!.ThesisId,
                ThesisLifecycleState.Validated,
                "Evidence supports every assumption.",
                actor,
                CancellationToken.None);

            Assert.NotNull(validated);
            Assert.Equal(ThesisLifecycleState.Validated, validated!.LifecycleState);

            var monitored = await lifecycle.TransitionAsync(
                submitted.ThesisId,
                ThesisLifecycleState.Monitored,
                "Position opened; monitoring evidence.",
                actor,
                CancellationToken.None);

            Assert.NotNull(monitored);
            Assert.Equal(ThesisLifecycleState.Monitored, monitored!.LifecycleState);

            var history = await lifecycle.GetHistoryAsync(submitted.ThesisId, CancellationToken.None);

            Assert.Equal(2, history.Count);

            var first = history[0];
            Assert.Equal(ThesisLifecycleState.Created, first.FromState);
            Assert.Equal(ThesisLifecycleState.Validated, first.ToState);
            Assert.Equal("Evidence supports every assumption.", first.Reason);
            Assert.Equal(actor.PrincipalId, first.ActorPrincipalId);
            Assert.Equal(actor.Name, first.ActorName);

            var second = history[1];
            Assert.Equal(ThesisLifecycleState.Validated, second.FromState);
            Assert.Equal(ThesisLifecycleState.Monitored, second.ToState);

            // The audit row is committed with the state change: the stored thesis agrees with the trail.
            using var readScope = _factory.Services.CreateScope();
            var db = readScope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            Assert.Equal(
                ThesisLifecycleState.Monitored,
                await db.Theses
                    .Where(thesis => thesis.ThesisId == submitted.ThesisId)
                    .Select(thesis => thesis.LifecycleState)
                    .SingleAsync(CancellationToken.None));

            Assert.Equal(
                2,
                await db.ThesisLifecycleTransitions
                    .CountAsync(transition => transition.ThesisId == submitted.ThesisId, CancellationToken.None));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ResubmittingAThesis_ReconcilesItsAssumptionsByIdentity()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IThesisService>();

            var first = await service.SubmitAsync(Draft(opportunityId), Actor, CancellationToken.None);
            Assert.NotNull(first);

            var kept = first!.Assumptions[0];
            var dropped = first.Assumptions[1];

            var second = await service.SubmitAsync(
                Draft(opportunityId) with
                {
                    Assumptions =
                    [
                        // Same identifier, new evidence: updated in place, so its identity survives.
                        new AssumptionDraft(kept.AssumptionId, "Data-centre revenue grows faster than 25%.", "Challenged", 60m, EvaluatedAt),
                        // A new assumption: the model mints its identifier.
                        new AssumptionDraft(null, "Free cash flow stays positive for four quarters.", "Unverified", 50m, null),
                    ],
                },
                Actor,
                CancellationToken.None);

            Assert.NotNull(second);
            Assert.Equal(2, second!.Assumptions.Count);
            Assert.Equal(kept.AssumptionId, second.Assumptions[0].AssumptionId);
            Assert.Equal("Data-centre revenue grows faster than 25%.", second.Assumptions[0].Statement);
            Assert.Equal("Challenged", second.Assumptions[0].ValidationStatus);
            Assert.DoesNotContain(second.Assumptions, assumption => assumption.AssumptionId == dropped.AssumptionId);
            Assert.All(second.Assumptions, assumption => Assert.NotEqual(Guid.Empty, assumption.AssumptionId));
            Assert.NotEqual(kept.AssumptionId, second.Assumptions[1].AssumptionId);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnIllegalMove_IsRefusedAndWritesNothing()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var lifecycle = scope.ServiceProvider.GetRequiredService<IThesisLifecycleService>();

            var submitted = await theses.SubmitAsync(Draft(opportunityId), Actor, CancellationToken.None);
            Assert.NotNull(submitted);

            var actor = new ThesisActor(Guid.NewGuid(), "Development Portfolio Manager");

            var exception = await Assert.ThrowsAsync<ThesisLifecycleException>(
                () => lifecycle.TransitionAsync(
                    submitted!.ThesisId,
                    ThesisLifecycleState.Monitored,
                    "Skipping validation.",
                    actor,
                    CancellationToken.None));

            Assert.Equal(ThesisLifecycleState.Created, exception.FromState);
            Assert.Equal(ThesisLifecycleState.Monitored, exception.ToState);

            using var readScope = _factory.Services.CreateScope();
            var db = readScope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

            Assert.Equal(
                ThesisLifecycleState.Created,
                await db.Theses
                    .Where(thesis => thesis.ThesisId == submitted.ThesisId)
                    .Select(thesis => thesis.LifecycleState)
                    .SingleAsync(CancellationToken.None));

            Assert.Empty(await lifecycle.GetHistoryAsync(submitted.ThesisId, CancellationToken.None));
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AThesisWithoutAssumptions_CannotBeValidated()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var lifecycle = scope.ServiceProvider.GetRequiredService<IThesisLifecycleService>();

            var submitted = await theses.SubmitAsync(
                Draft(opportunityId) with { Assumptions = [], Risks = [], Catalysts = [] },
                Actor,
                CancellationToken.None);

            Assert.NotNull(submitted);

            var exception = await Assert.ThrowsAsync<ThesisValidationException>(
                () => lifecycle.TransitionAsync(
                    submitted!.ThesisId,
                    ThesisLifecycleState.Validated,
                    "Nothing testable behind it.",
                    new ThesisActor(Guid.NewGuid(), "Development Portfolio Manager"),
                    CancellationToken.None));

            Assert.Contains(
                exception.Violations,
                violation => violation.Contains("explicit assumption", StringComparison.Ordinal));

            Assert.Equal(
                ThesisLifecycleState.Created,
                (await theses.GetByIdAsync(submitted.ThesisId, CancellationToken.None))!.LifecycleState);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task Contradiction_DegradesTheHealthScore_AndRaisesTheReviewFlag()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var scope = _factory.Services.CreateScope();
            var theses = scope.ServiceProvider.GetRequiredService<IThesisService>();
            var health = scope.ServiceProvider.GetRequiredService<IThesisHealthService>();

            var submitted = await theses.SubmitAsync(
                Draft(opportunityId) with
                {
                    Assumptions =
                    [
                        new AssumptionDraft(null, "Data-centre revenue grows faster than 20%.", "Validated", 90m, EvaluatedAt),
                        new AssumptionDraft(null, "Gross margin expands by at least a point.", "Validated", 90m, EvaluatedAt),
                    ],
                },
                Actor,
                CancellationToken.None);

            Assert.NotNull(submitted);

            var healthy = await health.AssessAsync(submitted!.ThesisId, CancellationToken.None);

            Assert.NotNull(healthy);
            Assert.True(healthy!.Assessment.IsAssessable);
            Assert.Equal(90m, healthy.Assessment.ThesisHealthScore);
            Assert.False(healthy.Assessment.RequiresHumanReview);
            Assert.False(healthy.ReviewFlagRaised);
            Assert.False(string.IsNullOrWhiteSpace(healthy.Assessment.EvidenceFingerprint));

            // Evidence arrives that contradicts the first assumption.
            var contradicted = await theses.RecordAssumptionEvidenceAsync(
                submitted.ThesisId,
                submitted.Assumptions[0].AssumptionId,
                "Contradicted",
                90m,
                EvaluatedAt.AddDays(1),
                CancellationToken.None);

            Assert.NotNull(contradicted);

            var degraded = await health.AssessAsync(submitted.ThesisId, CancellationToken.None);

            Assert.NotNull(degraded);
            Assert.Equal(45m, degraded!.Assessment.ThesisHealthScore);
            Assert.True(degraded.Assessment.IsAssessable);
            Assert.Equal(1, degraded.Assessment.ContradictedCount);
            Assert.True(degraded.Assessment.RequiresHumanReview);
            Assert.True(degraded.ReviewFlagRaised);
            Assert.Equal(45m, degraded.Thesis.ThesisHealthScore);
            Assert.True(degraded.Thesis.RequiresHumanReview);

            // The assessment is history, not a mutable column: both rows survive.
            var history = await health.GetHistoryAsync(submitted.ThesisId, 10, CancellationToken.None);
            Assert.Equal(2, history.Count);
            Assert.Equal(45m, history[0].ThesisHealthScore);
            Assert.Equal(90m, history[1].ThesisHealthScore);
            Assert.NotEqual(history[0].EvidenceFingerprint, history[1].EvidenceFingerprint);

            // The lifecycle state is untouched: analytics determined the fact, the transition records the decision.
            Assert.Equal(
                ThesisLifecycleState.Created,
                (await theses.GetByIdAsync(submitted.ThesisId, CancellationToken.None))!.LifecycleState);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ThesisEndpoints_MapDomainRefusalsToHttpStatusCodes()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(
                _factory,
                PiqWebApplicationFactory.PortfolioManagerUserName,
                PiqWebApplicationFactory.PortfolioManagerPassword);

            var submission = await client.PostAsJsonAsync("/api/thesis", new
            {
                opportunityId,
                thesisStatement = "Accelerated computing demand outruns the market's estimate.",
                confidenceScore = 70,
                predictabilityScore = 60,
                assumptions = new[]
                {
                    new
                    {
                        statement = "Data-centre revenue grows faster than 20% for four quarters.",
                        validationStatus = "Validated",
                        confidenceScore = 80,
                        lastEvaluatedDate = EvaluatedAt,
                    },
                },
                risks = Array.Empty<object>(),
                catalysts = Array.Empty<object>(),
            });

            Assert.Equal(HttpStatusCode.OK, submission.StatusCode);

            var read = await client.GetAsync($"/api/thesis/{opportunityId}");
            Assert.Equal(HttpStatusCode.OK, read.StatusCode);

            var payload = await read.Content.ReadFromJsonAsync<ThesisResponse>();
            Assert.NotNull(payload);
            Assert.NotEqual(Guid.Empty, payload!.ThesisId);

            // Created -> Monitored skips Validated: the sequence refuses it, and the API reports a conflict.
            var illegal = await client.PostAsJsonAsync(
                $"/api/thesis/{payload.ThesisId}/transitions",
                new { targetState = "Monitored", reason = "Skipping validation." });

            Assert.Equal(HttpStatusCode.Conflict, illegal.StatusCode);

            var validated = await client.PostAsJsonAsync(
                $"/api/thesis/{payload.ThesisId}/transitions",
                new { targetState = "Validated", reason = "Evidence supports every assumption." });

            Assert.Equal(HttpStatusCode.OK, validated.StatusCode);

            // An empty reason is a validation failure, not a silent unaudited move.
            var unexplained = await client.PostAsJsonAsync(
                $"/api/thesis/{payload.ThesisId}/transitions",
                new { targetState = "Monitored", reason = "  " });

            Assert.Equal(HttpStatusCode.BadRequest, unexplained.StatusCode);

            var assessment = await client.PostAsync(
                $"/api/thesis/{payload.ThesisId}/assessments",
                content: null);

            Assert.Equal(HttpStatusCode.OK, assessment.StatusCode);

            var missing = await client.GetAsync($"/api/thesis/{Guid.NewGuid()}");
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private static ThesisDraft Draft(Guid opportunityId) =>
        new(
            opportunityId,
            "Accelerated computing demand outruns the market's estimate for two more years.",
            70m,
            60m,
            [
                new AssumptionDraft(
                    null,
                    "Data-centre revenue grows faster than 20% for four quarters.",
                    "Validated",
                    80m,
                    EvaluatedAt),
                new AssumptionDraft(
                    null,
                    "Gross margin expands by at least a point year over year.",
                    "Unverified",
                    50m,
                    null),
            ],
            [
                new RiskFactorDraft(
                    "Export controls tighten",
                    "Further licensing restrictions would cap data-centre shipments.",
                    "High",
                    35m,
                    "Track policy announcements weekly."),
            ],
            [
                new CatalystDraft(
                    "Next-generation platform launch",
                    "A new architecture cycle lifts average selling price.",
                    EvaluatedAt.AddMonths(3),
                    "Positive"),
            ]);

    /// <summary>The fields of the thesis response this suite reads.</summary>
    private sealed record ThesisResponse(Guid ThesisId);
}

