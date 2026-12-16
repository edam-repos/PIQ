using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Scheduling;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors;
using PIQ.UnitTests.Connectors;

namespace PIQ.UnitTests.Scheduling;

/// <summary>
/// WI-0018 acceptance, at the level the scheduler actually needs proven: a recurring job resolves its provider
/// by capability, fans out over the tracked symbols, records every attempt and survives one provider failing
/// without losing the rest (PIQ 07 §2, §6). The payload-to-row path underneath is proven separately by
/// <c>CanonicalFingerprintTests</c> and the ingestion integration suite.
/// </summary>
public sealed class RecurringJobTests
{
    [Fact]
    public async Task MarketDataJob_FansOutOverTrackedSymbolsAndRecordsEveryRun()
    {
        var ingestion = new StubIngestionService();
        var job = CreateJob(
            ingestion,
            new StubTrackedOpportunityReader("AAPL", "MSFT"),
            new ScriptedMarketDataProvider());

        var result = await job.RunAsync(PiqRecurringJobIds.MarketDataHourly);

        // Two symbols x (identity + statistics + bars): the bar call is included because the profile declares
        // adjusted prices, and skipped when it does not.
        Assert.Equal(6, result.Runs);
        Assert.Equal(6, ingestion.Requests.Count);
        Assert.Empty(result.Failures);
        Assert.All(ingestion.Requests, request => Assert.Equal(PiqRecurringJobIds.MarketDataHourly, request.JobId));
        Assert.Equal(new[] { "AAPL", "MSFT" }, ingestion.Symbols);
        Assert.True(result.CanonicalRows > 0);
    }

    [Fact]
    public async Task MarketDataJob_ContinuesAfterOneProviderCallFails()
    {
        var ingestion = new StubIngestionService();
        var provider = new ScriptedMarketDataProvider(failQuotes: true);
        var job = CreateJob(ingestion, new StubTrackedOpportunityReader("AAPL"), provider);

        var result = await job.RunAsync(PiqRecurringJobIds.MarketDataHourly);

        var failure = Assert.Single(result.Failures);
        Assert.Contains("AAPL", failure, StringComparison.Ordinal);
        Assert.Contains("quote unavailable", failure, StringComparison.Ordinal);

        // The identity and bar pulls still ran: one symbol's failure never costs the batch.
        Assert.Equal(2, ingestion.Requests.Count);
        Assert.Equal(3, result.Runs);
    }

    [Fact]
    public async Task MarketDataJob_WithoutAConfiguredProvider_RecordsTheGapInsteadOfThrowing()
    {
        var job = CreateJob(
            new StubIngestionService(),
            new StubTrackedOpportunityReader("AAPL"),
            provider: null);

        var result = await job.RunAsync(PiqRecurringJobIds.MarketDataHourly);

        Assert.Equal(0, result.Runs);
        Assert.Single(result.Failures);
        Assert.Contains("No market-data provider", result.Failures[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task MarketDataJob_WithNoTrackedSymbols_DoesNothing()
    {
        var ingestion = new StubIngestionService();
        var job = CreateJob(ingestion, new StubTrackedOpportunityReader(), new ScriptedMarketDataProvider());

        var result = await job.RunAsync(PiqRecurringJobIds.MarketDataHourly);

        Assert.Equal(IngestionBatchResult.Empty, result);
        Assert.Empty(ingestion.Requests);
    }

    [Fact]
    public void RecurringJobIdentifiers_AreStableBecauseTheyAppearInProvenance()
    {
        // The id is written into every ingestion run and every fact, so renaming one silently breaks the
        // ability to answer "which schedule collected this?". Pin them here.
        Assert.Equal("piq-market-data-hourly", PiqRecurringJobIds.MarketDataHourly);
        Assert.Equal("piq-news-hourly", PiqRecurringJobIds.NewsHourly);
        Assert.Equal("piq-eod-indexing-daily", PiqRecurringJobIds.EndOfDayIndexing);
        Assert.Equal("piq-connector-audit-weekly", PiqRecurringJobIds.ConnectorAuditWeekly);
        Assert.Equal("piq-memory-maintenance-monthly", PiqRecurringJobIds.MemoryMaintenanceMonthly);
        Assert.Equal("piq-thesis-health-weekly", PiqRecurringJobIds.ThesisHealthWeekly);
    }

    private static MarketDataIngestionJob CreateJob(
        ICanonicalIngestionService ingestion,
        ITrackedOpportunityReader reader,
        IMarketDataProvider? provider)
    {
        var registry = new StubRegistry(provider);

        return new MarketDataIngestionJob(
            registry,
            ingestion,
            reader,
            new FixedTimeProvider(),
            NullLogger<MarketDataIngestionJob>.Instance);
    }

    private sealed class StubRegistry(IMarketDataProvider? provider) : IConnectorProviderRegistry
    {
        public IReadOnlyList<ProviderCapabilityProfile> Profiles =>
            provider is null ? [] : [provider.Profile];

        public IReadOnlyList<ConnectorAvailability> Availability => [];

        public TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
            where TProvider : class, IConnectorProvider =>
            provider is TProvider match && match.Profile.Serves(category) && match.Profile.Supports(capability) ? match : null;

        public IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
            where TProvider : class, IConnectorProvider =>
            provider is TProvider match ? [match] : [];
    }

    private sealed class StubTrackedOpportunityReader(params string[] symbols) : ITrackedOpportunityReader
    {
        public Task<IReadOnlyList<string>> ReadSymbolsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>(symbols);
    }

    private sealed class ScriptedMarketDataProvider : IMarketDataProvider
    {
        private readonly bool _failQuotes;

        public ScriptedMarketDataProvider(bool failQuotes = false) => _failQuotes = failQuotes;

        public ProviderCapabilityProfile Profile { get; } = TestProfiles.MarketData(
            "scripted",
            ProviderCapability.Delayed | ProviderCapability.Adjusted,
            datasets: ["quote"]);

        public bool IsConfigured => true;

        public Task<ProviderResponse> GetSecurityIdentityAsync(
            SecurityLookup lookup,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Payload(lookup.Symbol, "ticker-profile"));

        public Task<ProviderResponse> GetMarketStatisticsAsync(
            SecurityLookup lookup,
            CancellationToken cancellationToken = default) =>
            _failQuotes
                ? throw new ProviderTransportException(
                    "quote unavailable",
                    "scripted",
                    "https://scripted.test/quote",
                    System.Net.HttpStatusCode.ServiceUnavailable)
                : Task.FromResult(Payload(lookup.Symbol, "quote"));

        public Task<ProviderResponse> GetDailyBarsAsync(
            TradeBarRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Payload(request.Security.Symbol, "eod-bars"));

        private static ProviderResponse Payload(string symbol, string dataset) =>
            new()
            {
                ProviderId = "scripted",
                Category = DataCategory.MarketData,
                Format = ProviderPayloadFormat.Json,
                Dataset = dataset,
                Symbol = symbol,
                Payload = "{}",
                Provenance = TestProvenance.Create("scripted"),
            };
    }

    private sealed class StubIngestionService : ICanonicalIngestionService
    {
        public List<IngestionRequest> Requests { get; } = [];

        public Task<IngestionRollback?> DiscardNewOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IngestionRollback?>(null);

        public List<string> Symbols => Requests
            .Select(request => request.Response.Symbol!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        public Task<IngestionResult> IngestAsync(
            IngestionRequest request,
            CancellationToken cancellationToken = default)
        {
            Requests.Add(request);

            return Task.FromResult(new IngestionResult(
                Guid.NewGuid(),
                Guid.NewGuid(),
                CanonicalRowsInserted: 1,
                CanonicalRowsUpdated: 0,
                FactsRecorded: 1,
                SearchDocumentsIndexed: 0,
                CatalogPath: null,
                Warnings: []));
        }
    }
}
