using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Application.Analytics;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;
using PIQ.IntegrationTests.Security;
using PIQ.IntegrationTests.Support;
using PIQ.Infrastructure.Persistence;

namespace PIQ.IntegrationTests.Analytics;

/// <summary>
/// Proves <c>WAVE-6.3</c> (<c>WI-0323</c>): the weight contract is read, applied by a reviewed administrator action, and every later
/// score names the version it was weighted under — a code change no longer required.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ScoringWeightRouteTests : IClassFixture<PiqWebApplicationFactory>
{
    private const string AdminUser = "admin";
    private const string AdminPassword = "piq-test-admin-password";

    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly PiqWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the production wiring.</param>
    public ScoringWeightRouteTests(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task TheReadServesTheActiveContractOrTheBaselineWithItsReason()
    {
        using var client = await AnalystAsync();

        var read = await client.GetFromJsonAsync<ScoringWeightRead>("/api/analytics/scoring-weights", Options);

        Assert.NotNull(read);
        Assert.StartsWith("MOIF-W", read!.Active.Version, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(read.Note));
    }

    [Fact]
    public async Task AnAdministratorAppliesANewVersionAndTheScoreNamesIt()
    {
        using var client = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

        var before = await client.GetFromJsonAsync<ScoringWeightRead>("/api/analytics/scoring-weights", Options);
        var expected = MoifWeightSet.NextVersion(before!.Active.Version);

        var response = await client.PostAsJsonAsync(
            "/api/analytics/scoring-weights/apply",
            new
            {
                weights = new[] { 0.10m, 0.20m, 0.15m, 0.10m, 0.15m, 0.10m, 0.20m },
                label = "Test contract",
                source = "integration-test",
                note = "Applied by the integration suite and removed afterwards.",
            });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body[..Math.Min(400, body.Length)]}");

        var applied = JsonSerializer.Deserialize<ScoringWeightRead>(body, Options);
        Assert.NotNull(applied);
        Assert.True(applied!.IsApplied);
        Assert.Equal(expected, applied.Active.Version);

        try
        {
            var symbol = CanonicalSeed.NewSymbol();
            var opportunityId = await CanonicalSeed.CreateOpportunityAsync(_factory, symbol);

            try
            {
                using var scope = _factory.Services.CreateScope();
                var metrics = scope.ServiceProvider.GetRequiredService<IOpportunityMetricsService>();
                var scorecard = await metrics.ScoreAsync(opportunityId);

                Assert.NotNull(scorecard);
                Assert.Contains($"Weights {expected}", scorecard!.Rationale, StringComparison.Ordinal);
            }
            finally
            {
                await CanonicalSeed.DeleteAsync(_factory, symbol);
            }
        }
        finally
        {
            await RemoveAppliedAsync(expected);
        }
    }

    [Fact]
    public async Task APortfolioManagerCannotApplyAndAnInvalidSetIsRefused()
    {
        using var pm = await CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.PortfolioManagerUserName,
            PiqWebApplicationFactory.PortfolioManagerPassword);

        var forbidden = await pm.PostAsJsonAsync(
            "/api/analytics/scoring-weights/apply",
            new { weights = new[] { 0.10m, 0.20m, 0.15m, 0.10m, 0.15m, 0.10m, 0.20m } });

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var admin = await CanonicalSeed.CreateAuthenticatedClientAsync(_factory, AdminUser, AdminPassword);

        var invalid = await admin.PostAsJsonAsync(
            "/api/analytics/scoring-weights/apply",
            new { weights = new[] { 0.10m, 0.10m, 0.10m, 0.10m, 0.10m, 0.10m, 0.10m } });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private async Task RemoveAppliedAsync(string version)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        var profile = await db.ScoringWeightProfiles
            .FirstOrDefaultAsync(candidate => candidate.Version == version);

        if (profile is not null)
        {
            db.ScoringWeightProfiles.Remove(profile);
            await db.SaveChangesAsync();
        }
    }

    private Task<HttpClient> AnalystAsync() =>
        CanonicalSeed.CreateAuthenticatedClientAsync(
            _factory,
            PiqWebApplicationFactory.AnalystUserName,
            PiqWebApplicationFactory.AnalystPassword);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());

        return options;
    }
}
