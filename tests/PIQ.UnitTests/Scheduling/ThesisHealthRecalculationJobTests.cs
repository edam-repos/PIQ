using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Scheduling;
using PIQ.Application.Thesis;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Proves the scheduled thesis recalculation (WI-0075) without a database: every non-retired thesis is offered to
/// the health service, the run reports what happened, and one broken thesis cannot stop the rest of the run. What
/// the health service itself does with an unchanged fingerprint is proven against SQL Server in the integration
/// suite.
/// </summary>
public sealed class ThesisHealthRecalculationJobTests
{
    [Fact]
    public async Task RunAsync_RecalculatesEveryListedThesis_AndCountsTheOutcomes()
    {
        var assessedId = Guid.NewGuid();
        var unchangedId = Guid.NewGuid();
        var notFoundId = Guid.NewGuid();

        var health = new StubHealthService(new Dictionary<Guid, ThesisRecalculationResult>
        {
            [assessedId] = new(ThesisRecalculationOutcome.Assessed, Assessment(requiresReview: true)),
            [unchangedId] = new(ThesisRecalculationOutcome.Unchanged, null),
            [notFoundId] = new(ThesisRecalculationOutcome.NotFound, null),
        });

        var job = new ThesisHealthRecalculationJob(
            new StubThesisRepository([assessedId, unchangedId, notFoundId]),
            health,
            NullLogger<ThesisHealthRecalculationJob>.Instance);

        var result = await job.RunAsync(CancellationToken.None);

        Assert.Equal(3, result.Considered);
        Assert.Equal(1, result.Assessed);
        Assert.Equal(1, result.Unchanged);
        Assert.Equal(1, result.Flagged);
        Assert.Single(result.Failures);
        Assert.Equal([assessedId, unchangedId, notFoundId], health.Recalculated);
    }

    [Fact]
    public async Task RunAsync_DoesNotAskTheHealthServiceTwice_ForADuplicatedIdentifier()
    {
        var thesisId = Guid.NewGuid();
        var health = new StubHealthService(new Dictionary<Guid, ThesisRecalculationResult>
        {
            [thesisId] = new(ThesisRecalculationOutcome.Unchanged, null),
        });

        var job = new ThesisHealthRecalculationJob(
            new StubThesisRepository([thesisId, thesisId]),
            health,
            NullLogger<ThesisHealthRecalculationJob>.Instance);

        var result = await job.RunAsync(CancellationToken.None);

        Assert.Single(health.Recalculated, thesisId);
        Assert.Equal(1, result.Considered);
    }

    [Fact]
    public async Task RunAsync_IsolatesAFailure_AndKeepsGoing()
    {
        var brokenId = Guid.NewGuid();
        var healthyId = Guid.NewGuid();

        var health = new StubHealthService(
            new Dictionary<Guid, ThesisRecalculationResult>
            {
                [healthyId] = new(ThesisRecalculationOutcome.Assessed, Assessment(requiresReview: false)),
            },
            failFor: brokenId);

        var job = new ThesisHealthRecalculationJob(
            new StubThesisRepository([brokenId, healthyId]),
            health,
            NullLogger<ThesisHealthRecalculationJob>.Instance);

        var result = await job.RunAsync(CancellationToken.None);

        Assert.Equal(1, result.Assessed);
        Assert.Single(result.Failures);
        Assert.Contains(brokenId.ToString(), result.Failures[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RunAsync_WithNothingToDo_ReportsAnEmptyOutcome()
    {
        var job = new ThesisHealthRecalculationJob(
            new StubThesisRepository([]),
            new StubHealthService(new Dictionary<Guid, ThesisRecalculationResult>()),
            NullLogger<ThesisHealthRecalculationJob>.Instance);

        var result = await job.RunAsync(CancellationToken.None);

        Assert.Equal(0, result.Considered);
        Assert.Empty(result.Failures);
    }

    private static ThesisAssessmentModel Assessment(bool requiresReview) =>
        new(
            new ThesisHealthModel(
                Guid.NewGuid(),
                45m,
                IsAssessable: true,
                requiresReview,
                AssumptionCount: 2,
                ValidatedCount: 1,
                ChallengedCount: 0,
                ContradictedCount: 1,
                UnverifiedCount: 0,
                EvidenceFingerprint: new string('a', 64),
                Rationale: "One assumption is contradicted.",
                AssessedAt: DateTime.UtcNow),
            new ThesisModel(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "Statement",
                60m,
                55m,
                45m,
                ThesisLifecycleState.Monitored,
                [],
                requiresReview,
                DateTime.UtcNow,
                [],
                [],
                [],
                null,
                []),
            ReviewFlagRaised: requiresReview);

    private sealed class StubThesisRepository(IReadOnlyList<Guid> thesisIds) : IThesisRepository
    {
        public Task<IReadOnlyList<Guid>> ListAssessableThesisIdsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(thesisIds);

        public Task<InvestmentThesis?> FindByIdAsync(Guid thesisId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<InvestmentThesis?> FindByOpportunityAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<InvestmentThesis?> ReadByOpportunityAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<InvestmentThesis?> ReadByIdAsync(Guid thesisId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ThesisLifecycleTransition>> GetTransitionsAsync(
            Guid thesisId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Guid?> GetOpportunityIdAsync(Guid thesisId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ThesisHealthAssessment>> GetAssessmentsAsync(
            Guid thesisId,
            int take = 10,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<InvestmentThesis> AddAsync(
            InvestmentThesis thesis,
            Guid opportunityId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ThesisLifecycleTransition> AddTransitionAsync(
            ThesisLifecycleTransition transition,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ThesisHealthAssessment> AddAssessmentAsync(
            ThesisHealthAssessment assessment,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ThesisContentRevision> AddRevisionAsync(
            ThesisContentRevision revision,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ThesisContentRevision>> GetRevisionsAsync(
            Guid thesisId,
            int take = 20,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ThesisContentRevision?> GetLatestRevisionAsync(
            Guid thesisId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ThesisReviewCandidate>> ListRequiringReviewAsync(
            int take = 50,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubHealthService(
        IReadOnlyDictionary<Guid, ThesisRecalculationResult> outcomes,
        Guid? failFor = null) : IThesisHealthService
    {
        public List<Guid> Recalculated { get; } = [];

        public Task<ThesisRecalculationResult> RecalculateAsync(
            Guid thesisId,
            CancellationToken cancellationToken = default)
        {
            Recalculated.Add(thesisId);

            if (failFor is { } broken && broken == thesisId)
            {
                throw new InvalidOperationException("the evidence could not be read");
            }

            return Task.FromResult(outcomes.TryGetValue(thesisId, out var outcome)
                ? outcome
                : new ThesisRecalculationResult(ThesisRecalculationOutcome.NotFound, null));
        }

        public Task<ThesisAssessmentModel?> AssessAsync(
            Guid thesisId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ThesisHealthModel>> GetHistoryAsync(
            Guid thesisId,
            int take = 10,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
