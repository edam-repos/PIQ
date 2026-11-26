using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.MarketData;

/// <summary>
/// Proves <c>WI-0130</c> against the real system of record: the backtest route evaluates the platform's rule set over the
/// bars the ingestion path recorded, the answer names the window it read, no trade is executed at the session that
/// produced its signal, the same rows reproduce the same fingerprint, an invalid rule set is refused with a reason, and
/// an opportunity with no recorded bar answers a named absence rather than a zero result.
/// </summary>
[Trait("Category", "Integration")]
public sealed class BacktestRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production persistence and ingestion wiring.</param>
    public BacktestRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheRouteEvaluatesTheRuleSetOverTheRecordedHistoryAndNamesTheWindowItRead()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            // The aggregate's own two bars are recorded when the opportunity is created; the zigzag below adds 30 more,
            // so the platform holds 32 sessions and 30 of them can carry a signal at a 3-session slow window.
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            await CanonicalSeed.IngestBarsAsync(
                _factory,
                opportunityId,
                symbol,
                Zigzag(),
                firstSession: new DateTimeOffset(2025, 12, 1, 0, 0, 0, TimeSpan.Zero));

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/backtest?fast=2&slow=3");
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

            var result = JsonSerializer.Deserialize<OpportunityBacktestModel>(body, Options);

            Assert.NotNull(result);
            Assert.Equal(opportunityId, result!.OpportunityId);
            Assert.Equal(symbol, result.Symbol);
            Assert.Equal(2, result.RuleSet.FastWindow);
            Assert.Equal(3, result.RuleSet.SlowWindow);
            Assert.Equal(32, result.Coverage.RecordedSessions);
            Assert.Equal(30, result.Coverage.EvaluatedSessions);
            Assert.Null(result.Note);
            Assert.Equal(64, result.EvidenceFingerprint.Length);

            Assert.NotEmpty(result.Trades);
            Assert.Equal(result.Trades.Count, result.Statistics.ClosedTrades + result.Statistics.OpenTrades);

            foreach (var trade in result.Trades)
            {
                // The signal is read after the close and executed at the next recorded session's open.
                Assert.True(trade.EntrySession > trade.EntrySignalSession);
                Assert.True(trade.EntryPrice > 0m);

                if (trade.IsOpen)
                {
                    Assert.Null(trade.ExitSession);
                    Assert.Null(trade.ReturnPercent);
                    continue;
                }

                Assert.NotNull(trade.ExitSession);
                Assert.NotNull(trade.ExitSignalSession);
                Assert.True(trade.ExitSession > trade.ExitSignalSession);
                Assert.NotNull(trade.ReturnPercent);
                Assert.Equal(64, trade.EvidenceFingerprint.Length);
            }

            // The same recorded rows and the same rule set reproduce the same result.
            var again = await client.GetFromJsonAsync<OpportunityBacktestModel>(
                $"/api/opportunities/{opportunityId}/backtest?fast=2&slow=3",
                Options);

            Assert.NotNull(again);
            Assert.Equal(result.EvidenceFingerprint, again!.EvidenceFingerprint);
            Assert.Equal(result.Trades.Count, again.Trades.Count);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task ARuleSetTheCrossoverCannotEvaluateIsRefusedWithItsReason()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);
            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/backtest?fast=50&slow=20");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("fast window", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    [Fact]
    public async Task AnOpportunityWithNoRecordedBarAnswersANamedAbsenceRatherThanAZeroResult()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            // An opportunity whose market ingestion has not run: the aggregate exists and no session does. The rows are
            // removed here because the ingestion path always writes the chart that materialises the aggregate.
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
                var recorded = await db.TradeBars
                    .Where(bar => EF.Property<Guid>(bar, "OpportunityId") == opportunityId)
                    .ToListAsync(CancellationToken.None);

                db.TradeBars.RemoveRange(recorded);
                await db.SaveChangesAsync(CancellationToken.None);
            }

            using var client = await AnalystAsync();

            var response = await client.GetAsync($"/api/opportunities/{opportunityId}/backtest");
            var result = await response.Content.ReadFromJsonAsync<OpportunityBacktestModel>(Options);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(result);
            Assert.Empty(result!.Trades);
            Assert.Equal(0, result.Coverage.RecordedSessions);
            Assert.Equal(BacktestEngine.NoBarsNote, result.Note);
            Assert.Equal(0, result.Statistics.ClosedTrades);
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

        var response = await client.GetAsync($"/api/opportunities/{Guid.NewGuid()}/backtest");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TheRouteRequiresTheAnalyticsExecuteCapability()
    {
        var symbol = CanonicalSeed.NewSymbol();

        try
        {
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            using var anonymous = _factory.CreateClient();
            anonymous.DefaultRequestHeaders.Add(
                PiqSecurityHeaders.ApplicationToken,
                PiqWebApplicationFactory.ApplicationToken);

            var response = await anonymous.GetAsync($"/api/opportunities/{opportunityId}/backtest");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            await CanonicalSeed.DeleteAsync(_factory, symbol);
        }
    }

    /// <summary>A recorded series that crosses often enough to produce both closed and open trades.</summary>
    private static decimal[] Zigzag() =>
    [
        100m, 102m, 104m, 103m, 101m, 99m, 98m, 100m, 103m, 106m,
        105m, 102m, 99m, 97m, 99m, 102m, 104m, 101m, 98m, 96m,
        99m, 103m, 107m, 106m, 103m, 100m, 98m, 101m, 105m, 109m,
    ];

    private Task<HttpClient> AnalystAsync() =>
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
