using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using PIQ.Domain.Security;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Scheduling;

/// <summary>
/// Host with the ingestion scheduler switched on, plus an administrator identity. Kept separate from
/// <see cref="Security.PiqWebApplicationFactory"/> so the security and catalog suites never start a job server.
/// </summary>
public sealed class SchedulingWebApplicationFactory : Security.PiqWebApplicationFactory
{
    /// <summary>Administrator user name for the dashboard suite.</summary>
    public const string AdministratorUserName = "scheduler-admin";

    /// <summary>Administrator password for the dashboard suite.</summary>
    public const string AdministratorPassword = "piq-test-admin-password";

    /// <summary>Administrator display name.</summary>
    public const string AdministratorDisplayName = "Development Administrator";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PIQ:Scheduling:Enabled"] = "true",
                ["PIQ:Scheduling:WorkerCount"] = "1",
                ["PIQ:Scheduling:DashboardPath"] = "/hangfire",

                ["PIQ:Security:Default:Users:2:UserName"] = AdministratorUserName,
                ["PIQ:Security:Default:Users:2:Password"] = AdministratorPassword,
                ["PIQ:Security:Default:Users:2:DisplayName"] = AdministratorDisplayName,
                ["PIQ:Security:Default:Users:2:Capabilities:0"] = PiqCapabilities.OpportunityRead,
                ["PIQ:Security:Default:Users:2:Capabilities:1"] = PiqCapabilities.AdministrationManage,
            });
        });
    }
}

/// <summary>
/// WI-0017 acceptance: the scheduler dashboard is mounted at <c>/hangfire</c> and is guarded by the platform's
/// own authorization policy — an unauthenticated caller gets 401, an authenticated caller without
/// <c>Administration.Manage</c> gets 403, and an administrator reaches the dashboard (PIQ 06, PIQ 07 §2).
/// </summary>
[Trait("Category", "Integration")]
public sealed class SchedulingDashboardTests : IClassFixture<SchedulingWebApplicationFactory>
{
    private readonly SchedulingWebApplicationFactory _factory;

    /// <summary>Creates the suite.</summary>
    /// <param name="factory">Host with the scheduler enabled.</param>
    public SchedulingDashboardTests(SchedulingWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    [Fact]
    public async Task Dashboard_WithoutApplicationToken_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/hangfire");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_WithApplicationTokenButNoBearerToken_Returns401()
    {
        using var client = CreateClientWithApplicationToken();

        var response = await client.GetAsync("/hangfire");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_WithoutAdministrationCapability_Returns403()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(
            client,
            Security.PiqWebApplicationFactory.AnalystUserName,
            Security.PiqWebApplicationFactory.AnalystPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/hangfire");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_WithAdministrationCapability_ReturnsTheScheduler()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(
            client,
            SchedulingWebApplicationFactory.AdministratorUserName,
            SchedulingWebApplicationFactory.AdministratorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/hangfire");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("PIQ", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RecurringJobs_AreRegisteredInStorage()
    {
        using var client = CreateClientWithApplicationToken();
        var token = await GetUserTokenAsync(
            client,
            SchedulingWebApplicationFactory.AdministratorUserName,
            SchedulingWebApplicationFactory.AdministratorPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/hangfire/recurring");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("piq-market-data-hourly", content, StringComparison.Ordinal);
        Assert.Contains("piq-news-hourly", content, StringComparison.Ordinal);
        Assert.Contains("piq-eod-indexing-daily", content, StringComparison.Ordinal);
        Assert.Contains("piq-connector-audit-weekly", content, StringComparison.Ordinal);
        Assert.Contains("piq-memory-maintenance-monthly", content, StringComparison.Ordinal);
        Assert.Contains("piq-thesis-health-weekly", content, StringComparison.Ordinal);
    }

    private HttpClient CreateClientWithApplicationToken()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            PiqSecurityHeaders.ApplicationToken,
            Security.PiqWebApplicationFactory.ApplicationToken);

        return client;
    }

    private static async Task<string> GetUserTokenAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/security/development-token", new { userName, password });
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<SecurityEndpoints.DevelopmentTokenResponse>();
        Assert.NotNull(payload);

        return payload!.AccessToken;
    }
}
