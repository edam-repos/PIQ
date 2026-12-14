using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WAVE-5.2</c> (<c>WI-0302</c>): a listed chain written through the one ingestion path becomes recorded contracts, the
/// exposure read computes over them rather than a fixture, and a re-delivery updates the same contract instead of appending a
/// second.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OptionChainIngestionTests : IClassFixture<PiqWebApplicationFactory>
{
    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public OptionChainIngestionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task ARecordedChainFeedsTheExposureReadAndARedeliveryUpdatesIt()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            var first = await IngestAsync(opportunityId, symbol, callBid: 5.1m, putBid: 4.1m);

            Assert.True(first.CanonicalRowsInserted >= 2);

            using (var scope = _factory.Services.CreateScope())
            {
                var chain = await scope.ServiceProvider
                    .GetRequiredService<IOptionChainRepository>()
                    .ReadRecordedChainAsync(opportunityId);

                Assert.NotNull(chain);
                Assert.Equal(2, chain!.Contracts.Count);

                var call = Assert.Single(chain.Contracts, contract => contract.OptionType == "Call");
                Assert.Equal(200m, call.Strike);
                Assert.Equal(new DateTime(2026, 1, 1), call.ExpirationDate);
                Assert.Equal(8000, call.OpenInterest);

                var exposure = await scope.ServiceProvider
                    .GetRequiredService<IOptionExposureService>()
                    .GetAsync(opportunityId);

                Assert.NotNull(exposure);
                Assert.Equal(2, exposure!.ContractsRecorded);
                Assert.Equal(15000, exposure.TotalOpenInterest);
                Assert.Equal(8000, exposure.Calls.OpenInterest);
                Assert.Equal(7000, exposure.Puts.OpenInterest);

                // The provider publishes no Greeks, so the read does not invent one: the weighted Greeks are zero.
                Assert.Equal(0m, exposure.Calls.DeltaExposure);
            }

            // The same contract re-delivered (a new bid) updates the row rather than appending a second.
            var second = await IngestAsync(opportunityId, symbol, callBid: 5.5m, putBid: 4.4m);

            Assert.True(second.CanonicalRowsUpdated >= 1);

            using (var scope = _factory.Services.CreateScope())
            {
                var chain = await scope.ServiceProvider
                    .GetRequiredService<IOptionChainRepository>()
                    .ReadRecordedChainAsync(opportunityId);

                Assert.Equal(2, chain!.Contracts.Count);
                Assert.Equal(5.5m, Assert.Single(chain.Contracts, contract => contract.OptionType == "Call").Bid);
                Assert.Equal(4.4m, Assert.Single(chain.Contracts, contract => contract.OptionType == "Put").Bid);
            }
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private async Task<IngestionResult> IngestAsync(Guid opportunityId, string symbol, decimal callBid, decimal putBid)
    {
        var payload = $$"""
            {
              "optionChain": {
                "result": [
                  {
                    "underlyingSymbol": "{{symbol}}",
                    "options": [
                      {
                        "calls": [
                          { "contractSymbol": "{{symbol}}260101C00200000", "strike": 200, "bid": {{callBid}},
                            "ask": 5.4, "lastPrice": 5.2, "volume": 1200, "openInterest": 8000,
                            "impliedVolatility": 0.25, "expiration": 1767225600 }
                        ],
                        "puts": [
                          { "contractSymbol": "{{symbol}}260101P00200000", "strike": 200, "bid": {{putBid}},
                            "ask": 4.5, "lastPrice": 4.2, "volume": 900, "openInterest": 7000,
                            "impliedVolatility": 0.3, "expiration": 1767225600 }
                        ]
                      }
                    ]
                  }
                ],
                "error": null
              }
            }
            """;

        var response = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooOptionChain,
            Symbol = symbol,
            Payload = payload,
            Provenance = new ProviderProvenance(
                "yahoo",
                "options-v7",
                "yahoo-public-terms-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };

        using var scope = _factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion.IngestAsync(new IngestionRequest(response, opportunityId), CancellationToken.None);
    }
}
