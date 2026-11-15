namespace PIQ.WebAPI.Security;

/// <summary>
/// JWT authentication settings for the PIQ Web API, bound from the <c>Authentication</c>
/// configuration section.
/// </summary>
public sealed class JwtAuthenticationOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "Authentication";

    /// <summary>Microsoft Entra ID (production identity provider) settings.</summary>
    public EntraIdOptions EntraId { get; set; } = new();

    /// <summary>Local development token settings issued by the Default Security Provider.</summary>
    public LocalDevelopmentTokenOptions LocalDevelopment { get; set; } = new();
}

/// <summary>
/// Microsoft Entra ID bearer token settings (PIQ 04, §12 - Security, Identity &amp; Enterprise Access
/// Control). SSO and MFA are delivered by Entra ID through OAuth 2.0 / OpenID Connect.
/// </summary>
public sealed class EntraIdOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "Authentication:EntraId";

    /// <summary>Enables Entra ID bearer token validation.</summary>
    public bool Enabled { get; set; }

    /// <summary>Authority (issuer) of the Entra ID tenant, for example https://login.microsoftonline.com/{tenantId}/v2.0.</summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>Expected audience: the API application ID URI or client ID.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Requires HTTPS when retrieving OpenID Connect metadata. Keep enabled outside local testing.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>Delegated scopes requested by clients.</summary>
    public IList<string> Scopes { get; set; } = new List<string>();
}

/// <summary>
/// Development-only bearer token settings used to exercise secured endpoints without an external
/// identity provider (PIQ 06, §3.11 - Development Convenience Features).
/// </summary>
public sealed class LocalDevelopmentTokenOptions
{
    /// <summary>Configuration section that binds these options.</summary>
    public const string SectionName = "Authentication:LocalDevelopment";

    /// <summary>Enables issuance and validation of locally signed development tokens.</summary>
    public bool Enabled { get; set; }

    /// <summary>Issuer claim written into development tokens.</summary>
    public string Issuer { get; set; } = "PIQ.LocalDevelopment";

    /// <summary>Audience claim written into development tokens.</summary>
    public string Audience { get; set; } = "piq-api";

    /// <summary>HMAC signing key. MUST be supplied from configuration and MUST NOT be used in production.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Lifetime of issued development tokens in minutes.</summary>
    public int TokenLifetimeMinutes { get; set; } = 60;

    /// <summary>Minimum signing key length enforced for HS256 signatures.</summary>
    public const int MinimumSigningKeyLength = 32;

    /// <summary>True when token issuance and validation can be enabled safely.</summary>
    public bool IsUsable => Enabled && SigningKey.Length >= MinimumSigningKeyLength;
}
