using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Scheduling;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// Pins the scheduled company-news fan-out (<c>WAVE-3.33</c>, <c>WI-0215</c>): the job asks a symbol-scoped provider once per tracked
/// ticker, attributes each payload to its opportunity, and stops when the tier budget is spent. A general-feed-only provider is not a
/// company-news provider, so it is skipped rather than asked the same question twice.
/// </summary>
public sealed class NewsFanOutTests
{
    [Fact]
    public async Task TheJobAsksTheCompanyNewsProviderOncePerTrackedTicker()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var provider = new StubCompanyNewsProvider();
        var ingestion = new StubIngestion();
        var job = CreateJob(
            new StubRegistry(provider),
            ingestion,
            new StubTickers(("AAA", first), ("BBB", second)),
            new StubPolicy(allowance: 10));

        var result = await job.RunAsync("piq-news-hourly");

        // One general call for the market feed, then one company call per ticker.
        Assert.Equal(3, provider.Requests.Count);
        Assert.Equal(["AAA"], provider.Requests[1].Symbols!);
        Assert.Equal(["BBB"], provider.Requests[2].Symbols!);

        // The market-wide call carries no opportunity; the company calls carry the ticker's.
        Assert.Equal([first, second], ingestion.Opportunities.Where(id => id != Guid.Empty));
        // One general run plus one per ticker.
        Assert.Equal(3, result.Runs);
        Assert.Equal(3, result.CanonicalRows);
    }

    [Fact]
    public async Task ASpentBudgetStopsTheFanOutBeforeTheNextProviderCall()
    {
        var provider = new StubCompanyNewsProvider();
        var ingestion = new StubIngestion();
        var job = CreateJob(
            new StubRegistry(provider),
            ingestion,
            new StubTickers(("AAA", Guid.NewGuid()), ("BBB", Guid.NewGuid())),
            new StubPolicy(allowance: 1));

        var result = await job.RunAsync("piq-news-hourly");

        // The general call happens, then the first company call spends the allowance and the second is not asked.
        Assert.Equal(2, provider.Requests.Count);
        Assert.Single(ingestion.Opportunities, id => id != Guid.Empty);
        Assert.Contains(result.Failures, failure => failure.Contains("Developer tier", StringComparison.Ordinal));
    }

    private static NewsIngestionJob CreateJob(
        IConnectorProviderRegistry registry,
        ICanonicalIngestionService ingestion,
        ITrackedTickerReader tickers,
        IRefreshPolicy policy) =>
        new(registry, ingestion, tickers, policy, TimeProvider.System, NullLogger<NewsIngestionJob>.Instance);

    private sealed class StubCompanyNewsProvider : ICompanyNewsProvider
    {
        public List<NewsRequest> Requests { get; } = [];

        public ProviderCapabilityProfile Profile { get; } = new()
        {
            ProviderId = "stub-news",
            DisplayName = "Stub news",
            Categories = [DataCategory.News],
            Mode = ProviderMode.Passive,
            Capabilities = ProviderCapability.EventDriven,
            Freshness = ProviderFreshness.Realtime,
            Feed = "company-news",
            TermsVersion = "stub-terms",
        };

        public IReadOnlyList<string> Feeds { get; } = [];

        public bool IsConfigured => true;

        public Task<ProviderResponse> GetNewsAsync(NewsRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);

            return Task.FromResult(new ProviderResponse
            {
                ProviderId = "stub-news",
                Category = DataCategory.News,
                Format = ProviderPayloadFormat.Json,
                Dataset = "market-news",
                Symbol = request.Symbols?.FirstOrDefault(),
                Payload = "[]",
                Provenance = new ProviderProvenance("stub-news", "feed", "terms", DateTimeOffset.UtcNow, "unit-test"),
            });
        }
    }

    private sealed class StubRegistry(params INewsProvider[] news) : IConnectorProviderRegistry
    {
        public IReadOnlyList<ProviderCapabilityProfile> Profiles => [];

        public IReadOnlyList<ConnectorAvailability> Availability => [];

        public TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
            where TProvider : class, IConnectorProvider => null;

        public IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
            where TProvider : class, IConnectorProvider =>
            news.OfType<TProvider>().ToArray();
    }

    private sealed class StubIngestion : ICanonicalIngestionService
    {
        public List<Guid> Opportunities { get; } = [];

        public Task<IngestionRollback?> DiscardNewOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IngestionRollback?>(null);

        public Task<IngestionResult> IngestAsync(IngestionRequest request, CancellationToken cancellationToken = default)
        {
            Opportunities.Add(request.OpportunityId);

            return Task.FromResult(new IngestionResult(
                Guid.NewGuid(),
                request.OpportunityId,
                1,
                0,
                0,
                0,
                null,
                []));
        }
    }

    private sealed class StubTickers(params (string Symbol, Guid OpportunityId)[] tickers) : ITrackedTickerReader
    {
        public Task<IReadOnlyList<TrackedTicker>> ReadTickersAsync(CancellationToken cancellationToken = default, Guid? groupId = null) =>
            Task.FromResult<IReadOnlyList<TrackedTicker>>(
                tickers.Select(ticker => new TrackedTicker(ticker.OpportunityId, ticker.Symbol)).ToArray());
    }

    private sealed class StubPolicy(int allowance) : IRefreshPolicy
    {
        private int _spent;

        public RefreshPolicy Current { get; } = new(PIQ.Domain.Security.SubscriptionLevel.Developer, false, 10, 100, TimeSpan.FromHours(24));

        public Task<RefreshDecision> DecideAsync(int calls, CancellationToken cancellationToken = default)
        {
            var allowed = _spent < allowance;

            if (allowed)
            {
                _spent++;
            }

            var start = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

            return Task.FromResult(new RefreshDecision(
                allowed,
                allowed ? null : "The Developer tier allows 10 refresh calls a day.",
                Current,
                new RefreshBudget(start, start.AddDays(1), _spent, 10),
                new RefreshBudget(start, start.AddMonths(1), _spent, 100)));
        }
    }
}
