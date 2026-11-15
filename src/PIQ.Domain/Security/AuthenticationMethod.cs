namespace PIQ.Domain.Security;

/// <summary>
/// Authentication methods supported by PIQ security providers
/// (PIQ 06, §3.2 and §3.7 - Security Provider Profiles).
/// </summary>
public enum AuthenticationMethod
{
    /// <summary>OAuth 2.0 authorization flow.</summary>
    OAuth2 = 0,

    /// <summary>OpenID Connect identity layer.</summary>
    OpenIdConnect = 1,

    /// <summary>SAML assertion.</summary>
    Saml = 2,

    /// <summary>Signed JWT bearer token.</summary>
    Jwt = 3,

    /// <summary>Client certificate authentication.</summary>
    Certificate = 4,

    /// <summary>API key presented by an integration.</summary>
    ApiToken = 5,

    /// <summary>Service account credentials.</summary>
    ServiceAccount = 6,

    /// <summary>Local user name and password (development and standalone installations).</summary>
    LocalCredentials = 7,

    /// <summary>Platform credential presented by an agent identity.</summary>
    AgentToken = 8,
}
