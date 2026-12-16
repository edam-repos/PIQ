using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Opportunities;
using PIQ.Client.Shared;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

// The same vocabulary exists on both sides of the wire: the service says what it did, the client binds what it was told.
// The aliases keep each assertion unambiguous about which one it is pinning.
using ApplicationChange = PIQ.Application.Opportunities.OpportunityArchiveChange;
using ClientChange = PIQ.Client.Shared.OpportunityArchiveChange;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the archive lifecycle (<c>WAVE-3.21</c>, <c>DEC-146</c>) without a database or a server: a repeat call is a
/// no-op that reports the state, the archive instant comes from the platform clock, the list summary carries the state,
/// re-onboarding an archived symbol restores it without touching a provider, and the client posts the two routes and
/// binds what they answer.
/// </summary>
public sealed class OpportunityArchiveTests
{
    private static readonly DateTimeOffset ArchivedAt = new(2026, 11, 29, 20, 0, 0, TimeSpan.Zero);
    private static readonly Guid OpportunityId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

    [Fact]
    public async Task ArchivingATrackedTickerReportsWhatItWrote()
    {
        var lifecycle = new StubLifecycleRepository
        {
            ArchiveAnswer = new OpportunityArchiveRecord(OpportunityId, "PIQX", ArchivedAt, "pm", Changed: true),
        };

        var service = new OpportunityLifecycleService(lifecycle, new FixedClock(ArchivedAt));
        var state = await service.ArchiveAsync(OpportunityId, "pm");

        Assert.NotNull(state);
        Assert.Equal(ApplicationChange.Archived, state!.Change);
        Assert.True(state.IsArchived);
        Assert.True(state.Changed);
        Assert.Equal("PIQX", state.Symbol);
        Assert.Equal("pm", state.ArchivedBy);

        // The instant is the platform's clock, not the caller's — the route carries no timestamp.
        Assert.Equal(ArchivedAt, lifecycle.ArchivedInstant);
        Assert.Equal(OpportunityId, lifecycle.ArchivedId);
        Assert.Equal("pm", lifecycle.ArchivedByPrincipal);
    }

    [Fact]
    public async Task ARepeatArchiveIsANoOpThatReportsTheStateRatherThanAnError()
    {
        var lifecycle = new StubLifecycleRepository
        {
            ArchiveAnswer = new OpportunityArchiveRecord(OpportunityId, "PIQX", ArchivedAt, "pm", Changed: false),
        };

        var service = new OpportunityLifecycleService(lifecycle, new FixedClock(ArchivedAt.AddDays(1)));
        var state = await service.ArchiveAsync(OpportunityId, "admin");

        Assert.NotNull(state);
        Assert.Equal(ApplicationChange.AlreadyArchived, state!.Change);
        Assert.False(state.Changed);
        Assert.True(state.IsArchived);

        // The first archive is not overwritten by the second: the recorded instant and principal stand.
        Assert.Equal(ArchivedAt, state.ArchivedAt);
        Assert.Equal("pm", state.ArchivedBy);
    }

    [Fact]
    public async Task RestoringAnArchivedTickerReportsTheRestoreAndKeepsTheIdentifier()
    {
        var lifecycle = new StubLifecycleRepository
        {
            RestoreAnswer = new OpportunityArchiveRecord(OpportunityId, "PIQX", null, null, Changed: true),
        };

        var service = new OpportunityLifecycleService(lifecycle, new FixedClock(ArchivedAt));
        var state = await service.RestoreAsync(OpportunityId, "pm");

        Assert.NotNull(state);
        Assert.Equal(ApplicationChange.Restored, state!.Change);
        Assert.True(state.Changed);
        Assert.False(state.IsArchived);
        Assert.Null(state.ArchivedAt);
        Assert.Null(state.ArchivedBy);
        Assert.Equal(OpportunityId, state.OpportunityId);
        Assert.Equal(OpportunityId, lifecycle.RestoredId);
    }

    [Fact]
    public async Task RestoringATrackedTickerChangesNothing()
    {
        var lifecycle = new StubLifecycleRepository
        {
            RestoreAnswer = new OpportunityArchiveRecord(OpportunityId, "PIQX", null, null, Changed: false),
        };

        var service = new OpportunityLifecycleService(lifecycle, new FixedClock(ArchivedAt));
        var state = await service.RestoreAsync(OpportunityId, "pm");

        Assert.NotNull(state);
        Assert.Equal(ApplicationChange.AlreadyTracked, state!.Change);
        Assert.False(state.Changed);
        Assert.False(state.IsArchived);
    }

    [Fact]
    public async Task AnUnknownIdentifierIsAbsentSoTheRouteCanAnswer404()
    {
        var lifecycle = new StubLifecycleRepository { ArchiveAnswer = null, RestoreAnswer = null };
        var service = new OpportunityLifecycleService(lifecycle, new FixedClock(ArchivedAt));

        Assert.Null(await service.ArchiveAsync(Guid.NewGuid(), "pm"));
        Assert.Null(await service.RestoreAsync(Guid.NewGuid(), "pm"));
    }

    [Fact]
    public async Task TheListSummaryCarriesTheArchiveStateAndIsActiveStaysTheMarketValue()
    {
        var opportunity = ArchivedOpportunity("PIQX");
        var service = new OpportunityQueryService(
            new StubOpportunityRepository(opportunity),
            new StubFinancialRepository());

        var page = await service.ListAsync(new OpportunityQueryFilter());

        var summary = Assert.Single(page.Items);
        Assert.True(summary.IsArchived);
        Assert.Equal(ArchivedAt, summary.ArchivedAt);
        Assert.Equal("pm", summary.ArchivedBy);

        // IsActive is the market's fact and is not overloaded into the archive state (DEC-146 point 8).
        Assert.True(summary.IsActive);
    }

    [Fact]
    public void TheArchiveFilterDefaultsToExcludingArchivedRowsAndSurvivesNormalisation()
    {
        Assert.False(new OpportunityQueryFilter().IncludeArchived);
        Assert.True(new OpportunityQueryFilter(IncludeArchived: true).IncludeArchived);
        Assert.True(new OpportunityQueryFilter(Take: 10_000, IncludeArchived: true).Normalized().IncludeArchived);
    }

    [Fact]
    public async Task ReOnboardingAnArchivedSymbolRestoresItWithoutResolvingAProviderOrIngesting()
    {
        var opportunity = ArchivedOpportunity("PIQX");
        var lifecycle = new StubLifecycleRepository
        {
            RestoreAnswer = new OpportunityArchiveRecord(OpportunityId, "PIQX", null, null, Changed: true),
        };

        var onboarding = new OpportunityOnboardingService(
            new ForbiddenProviderRegistry(),
            new ForbiddenIngestion(),
            new StubOpportunityRepository(opportunity),
            lifecycle,
            new FixedClock(ArchivedAt),
            NullLogger<OpportunityOnboardingService>.Instance);

        var result = await onboarding.OnboardAsync(" piqx ", "pm");

        Assert.Equal(OnboardingOutcome.Restored, result.Outcome);
        Assert.Equal(OpportunityId, result.OpportunityId);
        Assert.Equal("PIQX", result.Symbol);
        Assert.Equal(OpportunityId, lifecycle.RestoredId);
        Assert.Contains("archived", result.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReOnboardingATrackedSymbolIsStillAConflictAndWritesNothing()
    {
        var opportunity = TrackedOpportunity("PIQX");
        var lifecycle = new StubLifecycleRepository();

        var onboarding = new OpportunityOnboardingService(
            new ForbiddenProviderRegistry(),
            new ForbiddenIngestion(),
            new StubOpportunityRepository(opportunity),
            lifecycle,
            new FixedClock(ArchivedAt),
            NullLogger<OpportunityOnboardingService>.Instance);

        var result = await onboarding.OnboardAsync("PIQX", "pm");

        Assert.Equal(OnboardingOutcome.AlreadyTracked, result.Outcome);
        Assert.Null(lifecycle.RestoredId);
    }

    [Fact]
    public async Task TheClientPostsTheArchiveRouteWithBothCredentialsAndBindsTheState()
    {
        var handler = new RecordingHandler("""
            {
              "change": "Archived",
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "archivedAt": "2026-11-29T20:00:00+00:00",
              "archivedBy": "pm",
              "isArchived": true,
              "changed": true
            }
            """);

        var client = SignedInClient(handler);
        var result = await client.ArchiveOpportunityAsync(OpportunityId);

        Assert.True(result.IsSuccess);
        Assert.Equal(ClientChange.Archived, result.Value!.Change);
        Assert.True(result.Value.IsArchived);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"/api/opportunities/{OpportunityId}/archive", request.RequestUri!.PathAndQuery);
        Assert.Equal("app-token", request.Headers.GetValues(PiqClientHeaders.ApplicationToken).Single());
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
    }

    [Fact]
    public async Task TheClientPostsTheRestoreRouteAndReportsARefusalAsAReason()
    {
        var handler = new RecordingHandler(
            """
            { "title": "Opportunity not found", "detail": "No canonical opportunity 'x' is recorded.", "status": 404 }
            """,
            HttpStatusCode.NotFound);

        var client = SignedInClient(handler);
        var result = await client.RestoreOpportunityAsync(OpportunityId);

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.Contains("Opportunity not found", result.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal($"/api/opportunities/{OpportunityId}/restore", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task AnUnsignedClientCannotChangeWhatThePlatformTracks()
    {
        var handler = new RecordingHandler("{}");
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            new PiqCredentials(),
            new PiqDiagnostics());

        var result = await client.ArchiveOpportunityAsync(OpportunityId);

        Assert.False(result.IsSuccess);
        Assert.Contains("Not signed in", result.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task TheOrdinaryListDoesNotAskForArchivedRowsAndTheFilterDoes()
    {
        var handler = new RecordingHandler("""{ "items": [], "totalCount": 0, "skip": 0, "take": 50 }""");
        var client = SignedInClient(handler);

        await client.GetOpportunitiesAsync();
        Assert.Equal("/api/opportunities?skip=0&take=50", handler.LastRequest!.RequestUri!.PathAndQuery);

        await client.GetOpportunitiesAsync(0, 50, includeArchived: true);
        Assert.Equal(
            "/api/opportunities?skip=0&take=50&includeArchived=true",
            handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public void AnArchivedRowOnTheWireBindsItsStateAndItsMarketFlag()
    {
        const string json = """
            {
              "items": [
                {
                  "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
                  "symbol": "PIQX",
                  "companyName": "PIQ Holdings",
                  "exchange": "NASDAQ",
                  "sector": "Technology",
                  "industry": "Software",
                  "isActive": true,
                  "archivedAt": "2026-11-29T20:00:00+00:00",
                  "archivedBy": "pm",
                  "thesis": {
                    "thesisId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
                    "thesisStatement": "x",
                    "confidenceScore": 1,
                    "predictabilityScore": 1,
                    "thesisHealthScore": 1,
                    "lifecycleState": "Monitored",
                    "requiresHumanReview": false,
                    "assumptionCount": 0,
                    "riskCount": 0,
                    "catalystCount": 0,
                    "lastHealthAssessmentAt": null
                  }
                }
              ],
              "totalCount": 1,
              "skip": 0,
              "take": 50
            }
            """;

        var page = JsonSerializer.Deserialize<OpportunityPage>(json, PiqClientJson.Options)!;
        var summary = Assert.Single(page.Items);

        Assert.True(summary.IsArchived);
        Assert.Equal(ArchivedAt, summary.ArchivedAt);
        Assert.Equal("pm", summary.ArchivedBy);
        Assert.True(summary.IsActive);
    }

    private static PiqApiClient SignedInClient(RecordingHandler handler)
    {
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Portfolio Manager", ["Opportunity.Update"]);

        return new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            new PiqDiagnostics());
    }

    private static OpportunityItem ArchivedOpportunity(string symbol)
    {
        var opportunity = TrackedOpportunity(symbol);
        opportunity.ArchivedAt = ArchivedAt;
        opportunity.ArchivedBy = "pm";

        return opportunity;
    }

    private static OpportunityItem TrackedOpportunity(string symbol)
    {
        var opportunity = new OpportunityItem
        {
            OpportunityId = OpportunityId,
            Identity = new SecurityIdentity
            {
                Symbol = symbol,
                CompanyName = "PIQ Holdings",
                Exchange = "NASDAQ",
                Sector = "Technology",
                Industry = "Software",
                IsActive = true,
            },
            Thesis = new InvestmentThesis
            {
                ThesisId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"),
                ThesisStatement = "Recurring revenue compounds faster than the sector.",
                LifecycleState = ThesisLifecycleState.Monitored,
            },
        };

        return opportunity;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubLifecycleRepository : IOpportunityLifecycleRepository
    {
        public OpportunityArchiveRecord? ArchiveAnswer { get; set; }

        public OpportunityArchiveRecord? RestoreAnswer { get; set; }

        public Guid? ArchivedId { get; private set; }

        public DateTimeOffset? ArchivedInstant { get; private set; }

        public string? ArchivedByPrincipal { get; private set; }

        public Guid? RestoredId { get; private set; }

        public Task<OpportunityArchiveRecord?> ArchiveAsync(
            Guid opportunityId,
            DateTimeOffset archivedAt,
            string archivedBy,
            CancellationToken cancellationToken = default)
        {
            ArchivedId = opportunityId;
            ArchivedInstant = archivedAt;
            ArchivedByPrincipal = archivedBy;

            return Task.FromResult(ArchiveAnswer);
        }

        public Task<OpportunityArchiveRecord?> RestoreAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default)
        {
            RestoredId = opportunityId;

            return Task.FromResult(RestoreAnswer);
        }
    }

    private sealed class StubOpportunityRepository(OpportunityItem opportunity) : IOpportunityRepository
    {
        public Task<OpportunityItem?> FindByIdAsync(Guid opportunityId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OpportunityItem?>(opportunity.OpportunityId == opportunityId ? opportunity : null);

        public Task<OpportunityItem?> FindBySymbolAsync(string symbol, CancellationToken cancellationToken = default) =>
            Task.FromResult<OpportunityItem?>(
                string.Equals(opportunity.Identity.Symbol, symbol.Trim(), StringComparison.OrdinalIgnoreCase)
                    ? opportunity
                    : null);

        public Task<IReadOnlyList<OpportunityItem>> QueryAsync(
            OpportunityQueryFilter filter,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OpportunityItem>>([opportunity]);

        public Task<int> CountAsync(OpportunityQueryFilter filter, CancellationToken cancellationToken = default) =>
            Task.FromResult(1);

        public Task<MarketStatistics?> GetMarketStatisticsAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<MarketStatistics?>(null);
    }

    private sealed class StubFinancialRepository : IFinancialPerformanceRepository
    {
        public Task<IReadOnlyList<FinancialPeriod>> GetPeriodsAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<FinancialPeriod>>([]);

        public Task<IReadOnlyList<SegmentPerformance>> GetSegmentsAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SegmentPerformance>>([]);

        public Task<FinancialPeriod?> GetLatestPeriodAsync(
            Guid opportunityId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<FinancialPeriod?>(null);
    }

    /// <summary>A registry that fails the test if onboarding asks for a provider: a restore needs none.</summary>
    private sealed class ForbiddenProviderRegistry : IConnectorProviderRegistry
    {
        public IReadOnlyList<ProviderCapabilityProfile> Profiles => [];

        public IReadOnlyList<ConnectorAvailability> Availability => [];

        public TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
            where TProvider : class, IConnectorProvider =>
            throw new InvalidOperationException("Restoring an archived symbol must not resolve a provider.");

        public IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
            where TProvider : class, IConnectorProvider =>
            throw new InvalidOperationException("Restoring an archived symbol must not resolve a provider.");
    }

    /// <summary>An ingestion path that fails the test if it is called: a restore writes no canonical row.</summary>
    private sealed class ForbiddenIngestion : ICanonicalIngestionService
    {
        public Task<IngestionResult> IngestAsync(
            IngestionRequest request,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Restoring an archived symbol must not ingest anything.");

        public Task<IngestionRollback?> DiscardNewOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Restoring an archived symbol must not discard anything.");
    }

    private sealed class RecordingHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;

            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
