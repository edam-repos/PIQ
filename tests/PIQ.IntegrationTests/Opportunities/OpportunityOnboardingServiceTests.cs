using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Application.Opportunities;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Opportunities;

/// <summary>
/// Proves <c>WAVE-6.20</c> (<c>WI-0347</c>): onboarding a ticker is all-or-nothing. A first add reads both provider answers before
/// writing anything; if the daily series cannot be read or written after the identity is recorded, the new row is discarded and the
/// route reports an error rather than leaving a half-recorded ticker behind.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OpportunityOnboardingServiceTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public OpportunityOnboardingServiceTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AProfileAndASeriesCreateTheTickerAndItsSession()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            var provider = new FakeProvider(symbol, BarsPayload(symbol));
            var onboarding = Build(scope, provider);

            var result = await onboarding.OnboardAsync(symbol, "integration-test");

            Assert.Equal(OnboardingOutcome.Created, result.Outcome);
            Assert.NotNull(result.OpportunityId);
            Assert.Equal(1, result.BarsRecorded);

            var stored = await scope.ServiceProvider
                .GetRequiredService<IOpportunityRepository>()
                .FindBySymbolAsync(symbol);

            Assert.NotNull(stored);
            Assert.Equal(symbol, stored!.Identity.Symbol);
            Assert.Equal("NASDAQ", stored.Identity.Exchange);
            Assert.Equal("Technology", stored.Identity.Sector);

            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var bars = await db.TradeBars
                .CountAsync(bar => EF.Property<Guid>(bar, "OpportunityId") == stored.OpportunityId);
            Assert.Equal(1, bars);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ASeriesThatCannotBeRecordedLeavesNoOpportunityBehind()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            using var scope = _factory.Services.CreateScope();
            // The profile is valid and would be recorded; the series payload carries no result, so its ingestion throws after
            // the identity has been written. The row must be discarded, not left as a ticker without a session.
            var provider = new FakeProvider(symbol, """{"chart":{"result":[],"error":null}}""");
            var onboarding = Build(scope, provider);

            var result = await onboarding.OnboardAsync(symbol, "integration-test");

            Assert.Equal(OnboardingOutcome.NotRecorded, result.Outcome);
            Assert.Null(result.OpportunityId);
            Assert.Contains("was not added", result.Note!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Rolled back:", result.Note!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("and its identity were removed", result.Note!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("no ticker was kept", result.Note!, StringComparison.OrdinalIgnoreCase);

            var stored = await scope.ServiceProvider
                .GetRequiredService<IOpportunityRepository>()
                .FindBySymbolAsync(symbol);

            Assert.Null(stored);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private OpportunityOnboardingService Build(IServiceScope scope, IMarketDataProvider provider) =>
        new(
            new SingleProviderRegistry(provider),
            scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>(),
            scope.ServiceProvider.GetRequiredService<IOpportunityRepository>(),
            scope.ServiceProvider.GetRequiredService<IOpportunityLifecycleRepository>(),
            TimeProvider.System,
            NullLogger<OpportunityOnboardingService>.Instance);

    private static string ProfilePayload(string symbol) => $$"""
        {
          "quotes": [
            {
              "symbol": "{{symbol}}",
              "longname": "{{symbol}} Holdings",
              "shortname": "{{symbol}}",
              "exchDisp": "NASDAQ",
              "quoteType": "EQUITY",
              "sector": "Technology",
              "industry": "Software"
            }
          ]
        }
        """;

    private static string BarsPayload(string symbol) => $$"""
        {
          "chart": {
            "result": [
              {
                "meta": { "symbol": "{{symbol}}" },
                "timestamp": [1762992000],
                "indicators": {
                  "quote": [
                    {
                      "open": [ 120.0 ],
                      "high": [ 122.0 ],
                      "low": [ 119.0 ],
                      "close": [ 121.5 ],
                      "volume": [ 1000000 ]
                    }
                  ],
                  "adjclose": [ { "adjclose": [ 121.5 ] } ]
                }
              }
            ],
            "error": null
          }
        }
        """;

    private sealed class FakeProvider(string symbol, string barsPayload) : IMarketDataProvider
    {
        public ProviderCapabilityProfile Profile { get; } = new()
        {
            ProviderId = "yahoo",
            DisplayName = "Yahoo Finance",
            Categories = [DataCategory.MarketData],
            Mode = ProviderMode.Active,
            Capabilities = ProviderCapability.Delayed,
            Freshness = ProviderFreshness.Delayed15Minutes,
            Feed = "test",
            TermsVersion = "test",
            Quota = ProviderQuota.Unlimited,
            Entitlement = ProviderEntitlement.Free,
            Datasets = [ProviderDatasets.YahooTickerProfile, ProviderDatasets.YahooDailyBars],
        };

        public bool IsConfigured => true;

        public Task<ProviderResponse> GetSecurityIdentityAsync(
            SecurityLookup lookup,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Response(ProviderDatasets.YahooTickerProfile, ProfilePayload(symbol)));

        public Task<ProviderResponse> GetDailyBarsAsync(
            TradeBarRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Response(ProviderDatasets.YahooDailyBars, barsPayload));

        public Task<ProviderResponse> GetMarketStatisticsAsync(
            SecurityLookup lookup,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Onboarding does not read a quote.");

        private ProviderResponse Response(string dataset, string payload) => new()
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = dataset,
            Symbol = symbol,
            Payload = payload,
            Provenance = new ProviderProvenance(
                "yahoo",
                dataset,
                "test",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };
    }

    private sealed class SingleProviderRegistry(IMarketDataProvider provider) : IConnectorProviderRegistry
    {
        public IReadOnlyList<ProviderCapabilityProfile> Profiles => [provider.Profile];

        public IReadOnlyList<ConnectorAvailability> Availability => [];

        public TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
            where TProvider : class, IConnectorProvider =>
            capability is ProviderCapability.Delayed && provider is TProvider match ? match : null;

        public IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
            where TProvider : class, IConnectorProvider =>
            provider is TProvider match ? [match] : [];
    }
}
