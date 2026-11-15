namespace PIQ.WebAPI.Security;

/// <summary>
/// Authentication scheme names used by the PIQ Web API. The default scheme is a policy scheme that
/// forwards to either the Entra ID or the local development bearer handler depending on the token
/// issuer, so both identity sources can be exercised without changing application code.
/// </summary>
public static class PiqAuthenticationSchemes
{
    /// <summary>Default policy scheme exposed to the authorization middleware.</summary>
    public const string Default = "PIQ";

    /// <summary>Microsoft Entra ID JWT bearer scheme.</summary>
    public const string EntraId = "PIQ.EntraId";

    /// <summary>Default Security Provider development JWT bearer scheme.</summary>
    public const string LocalDevelopment = "PIQ.LocalDevelopment";
}

/// <summary>HTTP headers and item keys used by the PIQ security pipeline.</summary>
public static class PiqSecurityHeaders
{
    /// <summary>Header carrying the platform application / subscription token (PIQ 06, §3.1).</summary>
    public const string ApplicationToken = "X-PIQ-Application-Token";

    /// <summary>HttpContext item key holding the validated application token result.</summary>
    public const string ApplicationTokenResult = "PIQ.Security.ApplicationToken";
}
