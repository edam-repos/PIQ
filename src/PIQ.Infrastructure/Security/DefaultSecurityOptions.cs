using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Security;

/// <summary>
/// Configuration for the Default Security Provider (PIQ 06, §3.11). No credential is compiled in: the
/// application token and the locally provisioned users come from configuration, and startup fails when they
/// are missing. Production deployments replace this provider with Entra ID or another enterprise security
/// connector.
/// </summary>
public sealed class DefaultSecurityOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "PIQ:Security:Default";

    /// <summary>
    /// Application token accepted at the first security checkpoint. No default is compiled in: the value
    /// arrives from configuration (<c>${PIQ_LOCAL_DEV_APPLICATION_TOKEN}</c> in development, a secret store
    /// elsewhere). Startup fails when it is missing (DEC-016).
    /// </summary>
    public string ApplicationToken { get; set; } = string.Empty;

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

    /// <summary>
    /// Locally provisioned users: the only source of local credentials. Nothing is compiled in, so an
    /// unconfigured installation has no local identities at all (DEC-016).
    /// </summary>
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
}
