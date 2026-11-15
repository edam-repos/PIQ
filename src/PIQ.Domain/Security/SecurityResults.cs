namespace PIQ.Domain.Security;

/// <summary>
/// Credential material presented to an authentication provider (PIQ 06, §3.2).
/// Only the members relevant to the requested <see cref="AuthenticationMethod"/> are populated.
/// </summary>
public sealed record AuthenticationRequest
{
    /// <summary>Method used by the caller.</summary>
    public required AuthenticationMethod Method { get; init; }

    /// <summary>Local user name, when authenticating with local credentials.</summary>
    public string? UserName { get; init; }

    /// <summary>
    /// Local password, when authenticating with local credentials. Local credentials are a
    /// development and standalone-installation convenience only (PIQ 06, §3.11).
    /// </summary>
    public string? Password { get; init; }

    /// <summary>Signed token presented by the caller.</summary>
    public string? Token { get; init; }

    /// <summary>API key presented by an integration.</summary>
    public string? ApiKey { get; init; }

    /// <summary>Tenant the caller claims to belong to.</summary>
    public string? TenantId { get; init; }
}

/// <summary>Result of an authentication attempt.</summary>
public sealed record AuthenticationResult
{
    /// <summary>Whether the principal was authenticated.</summary>
    public required bool Succeeded { get; init; }

    /// <summary>The authenticated principal, when successful.</summary>
    public SecurityPrincipal? Principal { get; init; }

    /// <summary>Reason the attempt failed, when unsuccessful.</summary>
    public string? FailureReason { get; init; }

    /// <summary>Expiry of the credential that was presented or issued.</summary>
    public DateTimeOffset? ExpiresOnUtc { get; init; }

    /// <summary>Creates a successful result.</summary>
    public static AuthenticationResult Success(SecurityPrincipal principal, DateTimeOffset? expiresOnUtc = null) =>
        new() { Succeeded = true, Principal = principal, ExpiresOnUtc = expiresOnUtc };

    /// <summary>Creates a failed result.</summary>
    public static AuthenticationResult Failure(string reason) =>
        new() { Succeeded = false, FailureReason = reason };
}

/// <summary>Result of an authorization decision.</summary>
public sealed record AuthorizationResult
{
    /// <summary>Whether the principal may perform the requested capability.</summary>
    public required bool IsAllowed { get; init; }

    /// <summary>Reason for the decision, recorded in the audit log.</summary>
    public string? Reason { get; init; }

    /// <summary>Creates an allow decision.</summary>
    public static AuthorizationResult Allow(string? reason = null) => new() { IsAllowed = true, Reason = reason };

    /// <summary>Creates a deny decision.</summary>
    public static AuthorizationResult Deny(string reason) => new() { IsAllowed = false, Reason = reason };
}

/// <summary>
/// Result of the first security checkpoint: validation of the application, API, license or
/// subscription token that must be presented before authentication
/// (PIQ 06, §3.1 - Application and Subscription Token Validation).
/// </summary>
public sealed record ApplicationTokenValidationResult
{
    /// <summary>Whether the platform credential is valid.</summary>
    public required bool IsValid { get; init; }

    /// <summary>Tenant resolved from the credential.</summary>
    public string? TenantId { get; init; }

    /// <summary>Subscription tier resolved from the credential.</summary>
    public SubscriptionLevel Subscription { get; init; } = SubscriptionLevel.Developer;

    /// <summary>Expiry of the platform credential, when it carries one.</summary>
    public DateTimeOffset? ExpiresOnUtc { get; init; }

    /// <summary>Reason the credential was rejected, when invalid.</summary>
    public string? Reason { get; init; }

    /// <summary>Creates a valid result.</summary>
    public static ApplicationTokenValidationResult Valid(string? tenantId, SubscriptionLevel subscription, DateTimeOffset? expiresOnUtc = null) =>
        new() { IsValid = true, TenantId = tenantId, Subscription = subscription, ExpiresOnUtc = expiresOnUtc };

    /// <summary>Creates an invalid result.</summary>
    public static ApplicationTokenValidationResult Invalid(string reason) =>
        new() { IsValid = false, Reason = reason };
}
