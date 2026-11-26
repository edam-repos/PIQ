using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WI-0038</c> against the real system of record: the option contracts recorded against an opportunity are
/// reachable over HTTP with their recorded implied volatility and Greeks, the read is scoped to that opportunity, the
/// chain is ordered by expiration then strike then option type so a caller draws a surface without sorting, an
/// opportunity with no recorded contract answers an empty chain with a note rather than an error, and the route is
/// guarded like every other opportunity-scoped read.
/// </summary>
/// <remarks>
/// The rows arrive through the system of record rather than a route because the platform has no write path for an
/// option chain yet; the read is what this wave adds. The note an empty chain carries is the platform's own sentence,
/// so the assertion compares it rather than a copy of its text.
/// </remarks>
[Trait("Category", "Integration")]
public sealed class OptionChainRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence wiring.</param>
    public OptionChainRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRouteReturnsTheRecordedContractsOfThatOpportunityOrderedForASurface()
    {
        var symbol = CanonicalSeed.NewSymbol();
        var otherSymbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            var otherId = await CanonicalSeed.CreateOpportunityAsync(_factory, otherSymbol);

            // Seeded out of order on purpose: the route is what puts a surface's axes in order.
            await AddContractsAsync(
                opportunityId,
                Contract("Call", 110m, new DateTime(2027, 2, 19), impliedVolatility: 0.34m, delta: 0.41m),
                Contract("Call", 100m, new DateTime(2027, 1, 15), impliedVolatility: 0.31m, delta: 0.62m),
                Contract("Call", 105m, new DateTime(2027, 1, 15), impliedVolatility: 0.32m, delta: 0.51m));

            await AddContractsAsync(
                otherId,
                Contract("Put", 90m, new DateTime(2027, 1, 15), impliedVolatility: 0.44m, delta: -0.35m));

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/option-chain");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var chain = JsonSerializer.Deserialize<OpportunityOptionChainModel>(body, Options);

            Assert.NotNull(chain);
            Assert.Equal(opportunityId, chain!.OpportunityId);
            Assert.Equal(symbol, chain.Symbol);
            Assert.Null(chain.Note);

            // Three of the four seeded contracts belong to this opportunity; the other opportunity's put is not leaked
            // into this chain.
            Assert.Equal(3, chain.TotalRecordedContracts);
            Assert.Equal(3, chain.Contracts.Count);
            Assert.All(chain.Contracts, contract => Assert.Equal("Call", contract.OptionType));

            // January before February, and inside January 100 before 105.
            Assert.Equal(new[] { 100m, 105m, 110m }, chain.Contracts.Select(contract => contract.Strike).ToArray());
            Assert.Equal(new DateTime(2027, 1, 15), chain.Contracts[0].ExpirationDate);
            Assert.Equal(new DateTime(2027, 2, 19), chain.Contracts[2].ExpirationDate);

            // The recorded numbers arrive unchanged: the platform prices nothing on the way out.
            Assert.Equal(0.31m, chain.Contracts[0].ImpliedVolatility);
            Assert.Equal(0.62m, chain.Contracts[0].Delta);
            Assert.Equal(0.021m, chain.Contracts[0].Gamma);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
            await CanonicalSeed.DeleteAsync(_factory, otherSymbol);
        }
    }

    [Fact]
    public async Task AnOpportunityWithNoRecordedContractAnswersAnEmptyChainWithANoteRatherThanAnError()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/option-chain");
            var chain = await response.Content.ReadFromJsonAsync<OpportunityOptionChainModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(chain);
            Assert.Empty(chain!.Contracts);
            Assert.Equal(0, chain.TotalRecordedContracts);
            Assert.Equal(OptionChainService.NoContractsRecordedNote, chain.Note);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnUnknownOpportunityIsReportedAsNotFound()
    {
        using var client = await AnalystAsync();

        var response = await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/option-chain");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TheRouteRequiresTheOpportunityReadCapability()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var response = await anonymous.GetAsync($"/api/opportunities/{opportunityId}/option-chain");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private async Task AddContractsAsync(Guid opportunityId, params OptionContract[] contracts)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        foreach (var contract in contracts)
        {
            // The canonical model carries no bare identifier (DEC-006): the opportunity link is a shadow property the
            // persistence configuration owns, so the seed sets it the way the configuration does.
            var entry = db.OptionContracts.Add(contract);
            entry.Property("OpportunityId").CurrentValue = opportunityId;
        }

        await db.SaveChangesAsync(CancellationToken.None);
    }

    private static OptionContract Contract(
        string optionType,
        decimal strike,
        DateTime expiration,
        decimal impliedVolatility,
        decimal delta) => new()
        {
            ContractId = $"{optionType}-{strike:0}-{expiration:yyyyMMdd}",
            OptionType = optionType,
            Strike = strike,
            ExpirationDate = expiration,
            Bid = 1.0m,
            Ask = 1.2m,
            LastPrice = 1.1m,
            Volume = 10,
            OpenInterest = 100,
            ImpliedVolatility = impliedVolatility,
            Delta = delta,
            Gamma = 0.021m,
            Theta = -0.014m,
            Vega = 0.118m,
            Rho = 0.019m,
        };

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
