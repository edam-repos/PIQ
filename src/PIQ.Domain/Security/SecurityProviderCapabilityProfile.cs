namespace PIQ.Domain.Security;

/// <summary>
/// Configurable capability profile published by every security provider
/// (PIQ 06, §3.7 - Security Provider Profiles). Mirrors the provider capability concept used for
/// data connectors so security itself remains pluggable.
/// </summary>
public sealed record SecurityProviderCapabilityProfile
{
    /// <summary>Name of the security provider publishing the profile.</summary>
    public string ProviderName { get; init; } = string.Empty;

    /// <summary>Authentication methods the provider can perform.</summary>
    public IReadOnlyList<AuthenticationMethod> SupportedMethods { get; init; } = [];

    /// <summary>Whether multi-factor authentication is enforced or supported.</summary>
    public bool SupportsMfa { get; init; }

    /// <summary>Default lifetime applied to issued tokens.</summary>
    public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromHours(8);

    /// <summary>Whether the provider manages server-side sessions.</summary>
    public bool SupportsSessionManagement { get; init; }

    /// <summary>Whether directory group membership can be consumed.</summary>
    public bool SupportsGroupIntegration { get; init; }

    /// <summary>Whether identity federation with an external IDP is supported.</summary>
    public bool SupportsFederation { get; init; }

    /// <summary>Whether the provider validates licensing and entitlements.</summary>
    public bool SupportsLicensing { get; init; }

    /// <summary>Whether delegated or on-behalf-of execution is supported.</summary>
    public bool SupportsDelegation { get; init; }
}
