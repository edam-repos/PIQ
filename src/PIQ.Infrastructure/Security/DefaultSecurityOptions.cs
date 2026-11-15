using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Security;

/// <summary>
/// Configuration for the Default Security Provider (PIQ 06, §3.11). The defaults are safe for local
/// development only; production deployments replace this provider with Entra ID or another
/// enterprise security connector.
/// </summary>
public sealed class DefaultSecurityOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "PIQ:Security:Default";

    /// <summary>Built-in application token accepted at the first security checkpoint.</summary>
    public string ApplicationToken { get; set; } = "piq-local-development-application-token";

    /// <summary>Tenant identifier assigned to locally provisioned principals.</summary>
    public string TenantId { get; set; } = "piq-local";

    /// <summary>Subscription tier assigned to locally provisioned principals.</summary>
    public SubscriptionLevel Subscription { get; set; } = SubscriptionLevel.Developer;

    /// <summary>
    /// Enables development-mode behaviour: local credentials, agent credentials and development
    /// convenience features. MUST be disabled outside development or demonstration environments.
    /// </summary>
    public bool DevelopmentMode { get; set; } = true;

    /// <summary>Enables development convenience features such as bearer token issuance.</summary>
    public bool EnableDevelopmentConvenience { get; set; } = true;

    /// <summary>Prefix used when the provider generates agent platform credentials.</summary>
    public string AgentTokenPrefix { get; set; } = "piq-agent-token";

    /// <summary>Lifetime applied to locally issued credentials.</summary>
    public TimeSpan TokenLifetime { get; set; } = TimeSpan.FromHours(8);

    /// <summary>API keys accepted from integrations when development mode is enabled.</summary>
    public IList<string> ApiKeys { get; set; } = new List<string>();

    /// <summary>Locally provisioned users. When empty, the built-in development users are used.</summary>
    public IList<DefaultSecurityUser> Users { get; set; } = new List<DefaultSecurityUser>();

    /// <summary>
    /// When enabled, principals bound to a tenant other than <see cref="TenantId"/> are denied.
    /// Disabled by default so locally issued and externally issued tokens can be exercised together
    /// during development (PIQ 06, §3.1 - Tenant Validation).
    /// </summary>
    public bool EnforceTenantBinding { get; set; }

    /// <summary>Maximum number of security events retained in the local audit sink.</summary>
    public int AuditCapacity { get; set; } = 1000;
}

/// <summary>
/// A locally provisioned user for the Default Security Provider (PIQ 06, §3.11 - Test users).
/// </summary>
public sealed class DefaultSecurityUser
{
    private static readonly IReadOnlyList<DefaultSecurityUser> BuiltIn =
    [
        new DefaultSecurityUser
        {
            UserName = "analyst",
            Password = "piq-dev-analyst!",
            DisplayName = "Development Analyst",
            Capabilities =
            [
                PiqCapabilities.OpportunityRead,
                PiqCapabilities.ThesisRead,
                PiqCapabilities.AnalyticsExecute,
            ],
        },
        new DefaultSecurityUser
        {
            UserName = "pm",
            Password = "piq-dev-pm!",
            DisplayName = "Development Portfolio Manager",
            Capabilities =
            [
                PiqCapabilities.OpportunityRead,
                PiqCapabilities.OpportunityUpdate,
                PiqCapabilities.ThesisRead,
                PiqCapabilities.ThesisModify,
                PiqCapabilities.AnalyticsExecute,
                PiqCapabilities.RiskExecute,
                PiqCapabilities.AgentExecute,
            ],
        },
        new DefaultSecurityUser
        {
            UserName = "admin",
            Password = "piq-dev-admin!",
            DisplayName = "Development Administrator",
            Capabilities = PiqCapabilities.All.ToList(),
        },
    ];

    /// <summary>Login name of the user.</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Development-only password. Production providers never store credentials in configuration;
    /// this member exists solely for local and standalone installations (PIQ 06, §3.11).
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Display name recorded on audit events.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Capabilities granted to the user.</summary>
    public IList<string> Capabilities { get; set; } = new List<string>();

    /// <summary>Built-in development users, used when no users are configured.</summary>
    public static IReadOnlyList<DefaultSecurityUser> Defaults => BuiltIn;
}
