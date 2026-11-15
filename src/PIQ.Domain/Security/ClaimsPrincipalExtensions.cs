using System.Security.Claims;

namespace PIQ.Domain.Security;

/// <summary>
/// Translates a provider-issued <see cref="ClaimsPrincipal"/> into the platform's canonical
/// <see cref="SecurityPrincipal"/>. Entra ID roles and OAuth scopes are interpreted as capabilities
/// when they match the platform capability vocabulary, so no provider-specific logic leaks into
/// application code (PIQ 06, §3.2-§3.3).
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Projects a claims principal onto the canonical security principal.</summary>
    /// <param name="claimsPrincipal">Principal produced by the authentication middleware.</param>
    /// <returns>
    /// The canonical principal, or <see cref="SecurityPrincipal.Anonymous"/> when the caller is not
    /// authenticated.
    /// </returns>
    public static SecurityPrincipal ToSecurityPrincipal(this ClaimsPrincipal? claimsPrincipal)
    {
        if (claimsPrincipal?.Identity is not { IsAuthenticated: true })
        {
            return SecurityPrincipal.Anonymous;
        }

        var name = FirstValue(
            claimsPrincipal,
            ClaimTypes.Name,
            "name",
            "unique_name",
            "preferred_username",
            PiqClaims.Subject) ?? "unknown";

        var tenantId = FirstValue(
            claimsPrincipal,
            PiqClaims.Tenant,
            PiqClaims.TenantObjectId,
            "http://schemas.microsoft.com/identity/claims/tenantid") ?? string.Empty;

        var capabilities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in claimsPrincipal.FindAll(PiqClaims.Capability))
        {
            AddCapability(capabilities, claim.Value);
        }

        // Entra ID application roles and delegated scopes may name capabilities directly.
        foreach (var claim in claimsPrincipal.FindAll(PiqClaims.Roles).Concat(claimsPrincipal.FindAll(ClaimTypes.Role)))
        {
            AddCapability(capabilities, claim.Value);
        }

        foreach (var claim in claimsPrincipal.FindAll(PiqClaims.Scope).Concat(claimsPrincipal.FindAll(PiqClaims.ScopeAlternate)))
        {
            foreach (var scope in claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                AddCapability(capabilities, scope);
            }
        }

        var deniedCapabilities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in claimsPrincipal.FindAll(PiqClaims.DeniedCapability))
        {
            AddCapability(deniedCapabilities, claim.Value);
        }

        var principalType = Enum.TryParse<SecurityPrincipalType>(
            FirstValue(claimsPrincipal, PiqClaims.PrincipalType),
            ignoreCase: true,
            out var parsedType)
            ? parsedType
            : SecurityPrincipalType.User;

        PiqAgentRole? agentRole = Enum.TryParse<PiqAgentRole>(
            FirstValue(claimsPrincipal, PiqClaims.AgentRole),
            ignoreCase: true,
            out var parsedRole)
            ? parsedRole
            : null;

        var subscription = Enum.TryParse<SubscriptionLevel>(
            FirstValue(claimsPrincipal, PiqClaims.Subscription),
            ignoreCase: true,
            out var parsedSubscription)
            ? parsedSubscription
            : SubscriptionLevel.Developer;

        return new SecurityPrincipal
        {
            PrincipalId = ResolvePrincipalId(claimsPrincipal, name),
            Name = name,
            PrincipalType = principalType,
            TenantId = tenantId,
            Subscription = subscription,
            Capabilities = capabilities,
            DeniedCapabilities = deniedCapabilities,
            AgentRole = agentRole,
            DelegatedFrom = FirstValue(claimsPrincipal, PiqClaims.DelegatedFrom),
        };
    }

    private static void AddCapability(HashSet<string> capabilities, string? value)
    {
        if (PiqCapabilities.IsKnown(value))
        {
            capabilities.Add(value!);
        }
    }

    private static Guid ResolvePrincipalId(ClaimsPrincipal claimsPrincipal, string name)
    {
        var candidate = FirstValue(
            claimsPrincipal,
            PiqClaims.PrincipalId,
            PiqClaims.ObjectId,
            ClaimTypes.NameIdentifier,
            PiqClaims.Subject);

        if (Guid.TryParse(candidate, out var principalId) && principalId != Guid.Empty)
        {
            return principalId;
        }

        return DeterministicGuid.Create($"PIQ.Principal.{name}");
    }

    private static string? FirstValue(ClaimsPrincipal claimsPrincipal, params string[] claimTypes)
    {
        foreach (var claimType in claimTypes)
        {
            if (string.IsNullOrEmpty(claimType))
            {
                continue;
            }

            var value = claimsPrincipal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
