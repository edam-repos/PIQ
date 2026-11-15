using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Boots the PIQ Web API in the <c>Development</c> environment so the shipped development security
/// configuration (local development tokens and the default application token) is exercised end to end.
/// </summary>
public sealed class PiqWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Application token configured for the integration test host.</summary>
    public const string ApplicationToken = "piq-integration-test-application-token";

    /// <summary>HMAC signing key configured for the integration test host.</summary>
    public const string SigningKey = "piq-integration-test-signing-key-at-least-32-characters";

    /// <summary>Local user with read-only analytical capabilities.</summary>
    public const string AnalystUserName = "analyst";

    /// <summary>Password of the integration test analyst.</summary>
    public const string AnalystPassword = "piq-dev-analyst!";

    /// <summary>Local user with thesis modification and agent execution capabilities.</summary>
    public const string PortfolioManagerUserName = "pm";

    /// <summary>Password of the integration test portfolio manager.</summary>
    public const string PortfolioManagerPassword = "piq-dev-pm!";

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
            });
        });
    }
}
