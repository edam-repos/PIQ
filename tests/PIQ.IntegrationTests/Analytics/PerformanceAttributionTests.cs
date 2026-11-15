using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves WI-0027 against the real system of record: the recorded window decomposes into capital gain, option premium
/// and dividends whose parts add to the total, the decomposition is recorded against the session it ends on, and
/// attributing the same session twice replaces the numbers instead of appending a second opinion.
/// </summary>
[Trait("Category", "Integration")]
public sealed class PerformanceAttributionTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and application wiring.</param>
    public PerformanceAttributionTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task AttributingAnEquityWindow_DecomposesPriceChangeAndReconciles()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 240m);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, [200m, 220m]);

            using var client = await Analyst();

            var response = await client.PostAsync(
                $"/api/opportunities/{opportunityId}/attribution",
                content: null);
            var attribution = await response.Content.ReadFromJsonAsync<PerformanceAttributionModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(attribution);

            // The window runs from the first recorded session (200) to the last (240): twenty percent from the shares,
            // nothing written against them. The fixture's two seeded bars sit between those two dates.
            Assert.Equal(PositionStrategy.Equity, attribution!.Strategy);
            Assert.Equal(20.00m, attribution.CapitalGainReturn);
            Assert.Equal(0m, attribution.PremiumIncomeReturn);
            Assert.Equal(0m, attribution.DividendReturn);
            Assert.Equal(20.00m, attribution.TotalReturn);
            Assert.True(attribution.ComponentsReconcile);

            // The measurement lands on the session the window ends on, and the record agrees with the response.
            var state = await client.GetFromJsonAsync<PerformanceAttributionStateModel>(
                $"/api/opportunities/{opportunityId}/attribution",
                Options);

            Assert.NotNull(state);
            Assert.NotNull(state!.Latest);
            Assert.Equal(attribution.MeasurementDate, state.Latest!.MeasurementDate);
            Assert.Equal(20.00m, state.Latest.TotalReturn);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AttributingACoveredCall_AddsTheRecordedPremiumToTheReturn()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 240m);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, [200m, 220m]);
            await AddContractAsync(opportunityId, "CALL-120", "Call", entryDate: new DateTime(2025, 11, 2, 0, 0, 0, DateTimeKind.Utc));

            using var client = await Analyst();

            var attribution = await (await client.PostAsync(
                    $"/api/opportunities/{opportunityId}/attribution",
                    content: null))
                .Content
                .ReadFromJsonAsync<PerformanceAttributionModel>(Options);

            Assert.NotNull(attribution);

            // A written call paying 2.00 against a 200 entry price is 1.00 % of the committed capital.
            Assert.Equal(PositionStrategy.CoveredCall, attribution!.Strategy);
            Assert.Equal(1.00m, attribution.PremiumIncomeReturn);
            Assert.Equal(20.00m, attribution.CapitalGainReturn);
            Assert.Equal(21.00m, attribution.TotalReturn);
            Assert.True(attribution.ComponentsReconcile);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AttributingTheSameSessionTwice_ReplacesRatherThanAppends()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol, close: 240m);
            await CanonicalSeed.IngestBarsAsync(_factory, opportunityId, symbol, [200m, 220m]);

            using var client = await Analyst();

            await client.PostAsync($"/api/opportunities/{opportunityId}/attribution", content: null);
            await client.PostAsync($"/api/opportunities/{opportunityId}/attribution", content: null);

            var state = await client.GetFromJsonAsync<PerformanceAttributionStateModel>(
                $"/api/opportunities/{opportunityId}/attribution",
                Options);

            Assert.NotNull(state);
            Assert.Single(state!.History);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var rows = await db.PerformanceRecords
                .Where(record => EF.Property<Guid>(record, "OpportunityId") == opportunityId)
                .CountAsync(CancellationToken.None);

            Assert.Equal(1, rows);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AttributingAnUnknownOpportunity_ReportsNotFound()
    {
        using var client = await Analyst();
        var unknown = Guid.NewGuid();

        var read = await client.GetAsync($"/api/opportunities/{unknown}/attribution");
        var write = await client.PostAsync($"/api/opportunities/{unknown}/attribution", content: null);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
    }

    /// <summary>
    /// Records one option contract against an opportunity. Option chains are not produced by any connector payload
    /// reader yet, so the row is appended directly — the same recorded gap `CanonicalSeed.AddFinancialsAsync` covers
    /// for reported statements, logged as a `PROPOSED` discovery rather than papered over.
    /// </summary>
    private async Task AddContractAsync(
        Guid opportunityId,
        string contractId,
        string optionType,
        DateTime entryDate)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var contract = new OptionContract
        {
            ContractId = contractId,
            OptionType = optionType,
            Strike = 120m,
            ExpirationDate = entryDate.AddDays(45),
            Bid = 1.9m,
            Ask = 2.1m,
            LastPrice = 2.0m,
            OpenInterest = 1200,
            Delta = 0.32m,
            ImpliedVolatility = 0.38m,
        };

        db.OptionContracts.Add(contract);
        db.Entry(contract).Property("OpportunityId").CurrentValue = opportunityId;

        await db.SaveChangesAsync(CancellationToken.None);
    }

    private Task<HttpClient> Analyst() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }
}
