using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using PIQ.Domain.Security;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Boots the PIQ Web API in the <c>Development</c> environment so the shipped development security
/// configuration (local development tokens and the default application token) is exercised end to end.
/// </summary>
public class PiqWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Application token configured for the integration test host.</summary>
    public const string ApplicationToken = "piq-integration-test-application-token";

    /// <summary>HMAC signing key configured for the integration test host.</summary>
    public const string SigningKey = "piq-integration-test-signing-key-at-least-32-characters";

    /// <summary>Local user with read-only analytical capabilities.</summary>
    public const string AnalystUserName = "analyst";

    /// <summary>Password of the integration test analyst.</summary>
    public const string AnalystPassword = "piq-test-analyst-password";

    /// <summary>Local user with thesis modification and agent execution capabilities.</summary>
    public const string PortfolioManagerUserName = "pm";

    /// <summary>Password of the integration test portfolio manager.</summary>
    public const string PortfolioManagerPassword = "piq-test-pm-password";

    /// <summary>Display name recorded for the integration test analyst.</summary>
    public const string AnalystDisplayName = "Development Analyst";

    /// <summary>Display name recorded for the integration test portfolio manager.</summary>
    public const string PortfolioManagerDisplayName = "Development Portfolio Manager";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PIQ:Security:RequireApplicationToken"] = "true",
                ["PIQ:Security:Default:ApplicationToken"] = ApplicationToken,
                ["PIQ:Security:Default:TenantId"] = "piq-integration",
                ["PIQ:Security:Default:DevelopmentMode"] = "true",
                ["PIQ:Security:Default:EnableDevelopmentConvenience"] = "true",
                ["Authentication:LocalDevelopment:Enabled"] = "true",
                ["Authentication:LocalDevelopment:Issuer"] = "PIQ.LocalDevelopment",
                ["Authentication:LocalDevelopment:Audience"] = "piq-api",
                ["Authentication:LocalDevelopment:SigningKey"] = SigningKey,
                ["Authentication:LocalDevelopment:TokenLifetimeMinutes"] = "30",
                ["PIQ:Content:Root"] = Path.Combine(Path.GetTempPath(), "piq-catalog-integration-tests"),

                // A test host must not write to the Windows Event Log: that write needs a privilege the test
                // runner does not hold, and the resulting logging failure aborts startup with a misleading
                // error. Silencing the provider keeps the suite honest about what actually failed.
                ["Logging:EventLog:LogLevel:Default"] = "None",

                // The scheduler is a host concern (Hangfire on the system of record). A test host must not
                // start a job server, or every suite would inherit its polling and its storage locks; the
                // dashboard suite below turns it back on deliberately (WI-0017).
                ["PIQ:Scheduling:Enabled"] = "false",

                // Local identities are configuration, not code (DEC-016): the test host supplies its own two
                // users so the suite never depends on the developer's .env.
                // WAVE-6.1 (WI-0305): tests own the bus; the hosted loop is started only where a fact drives it.
            ["PIQ:Agents:TurnLoop"] = "false",
            ["PIQ:Security:Default:Users:0:UserName"] = AnalystUserName,
                ["PIQ:Security:Default:Users:0:Password"] = AnalystPassword,
                ["PIQ:Security:Default:Users:0:DisplayName"] = AnalystDisplayName,
                ["PIQ:Security:Default:Users:0:Capabilities:0"] = PiqCapabilities.OpportunityRead,
                ["PIQ:Security:Default:Users:0:Capabilities:1"] = PiqCapabilities.ThesisRead,
                ["PIQ:Security:Default:Users:0:Capabilities:2"] = PiqCapabilities.AnalyticsExecute,

                ["PIQ:Security:Default:Users:1:UserName"] = PortfolioManagerUserName,
                ["PIQ:Security:Default:Users:1:Password"] = PortfolioManagerPassword,
            ["PIQ:Security:Default:Users:2:UserName"] = "admin",
            ["PIQ:Security:Default:Users:2:Password"] = "piq-test-admin-password",
                ["PIQ:Security:Default:Users:1:DisplayName"] = PortfolioManagerDisplayName,
                ["PIQ:Security:Default:Users:1:Capabilities:0"] = PiqCapabilities.OpportunityRead,
                ["PIQ:Security:Default:Users:1:Capabilities:1"] = PiqCapabilities.OpportunityUpdate,
                ["PIQ:Security:Default:Users:1:Capabilities:2"] = PiqCapabilities.ThesisRead,
                ["PIQ:Security:Default:Users:1:Capabilities:3"] = PiqCapabilities.ThesisModify,
                ["PIQ:Security:Default:Users:1:Capabilities:4"] = PiqCapabilities.AnalyticsExecute,
                ["PIQ:Security:Default:Users:1:Capabilities:5"] = PiqCapabilities.RiskExecute,
                ["PIQ:Security:Default:Users:1:Capabilities:6"] = PiqCapabilities.AgentExecute,
            });
        });
    }
}
