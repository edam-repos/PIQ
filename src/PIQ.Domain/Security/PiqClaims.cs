namespace PIQ.Domain.Security;

/// <summary>
/// Claim types that carry PIQ identity, scope and capability information inside a bearer token.
/// The vocabulary is deliberately provider-neutral so that Microsoft Entra ID, the Default Security
/// Provider and any future identity provider can all express the same principal shape (PIQ 06, §3.2).
/// </summary>
public static class PiqClaims
{
    /// <summary>Capability granted to the principal. Repeatable.</summary>
    public const string Capability = "piq_capability";

    /// <summary>Capability explicitly denied to the principal. Repeatable.</summary>
    public const string DeniedCapability = "piq_denied_capability";

    /// <summary>Kind of principal (User, Agent, Service, Connector, System).</summary>
    public const string PrincipalType = "piq_principal_type";

    /// <summary>Stable principal identifier.</summary>
    public const string PrincipalId = "piq_principal_id";

    /// <summary>Agent role when the principal is a PIQ agent.</summary>
    public const string AgentRole = "piq_agent_role";

    /// <summary>Tenant the principal is bound to.</summary>
    public const string Tenant = "piq_tenant";

    /// <summary>Subscription tier of the principal.</summary>
    public const string Subscription = "piq_subscription";

    /// <summary>Originating principal when acting under delegation (PIQ 06, §3.8).</summary>
    public const string DelegatedFrom = "piq_delegated_from";

    /// <summary>Standard JWT scope claim.</summary>
    public const string Scope = "scp";

    /// <summary>Alternate OAuth 2.0 scope claim.</summary>
    public const string ScopeAlternate = "scope";

    /// <summary>Standard JWT roles claim.</summary>
    public const string Roles = "roles";

    /// <summary>OpenID Connect subject claim.</summary>
    public const string Subject = "sub";

    /// <summary>Microsoft Entra object identifier claim.</summary>
    public const string ObjectId = "oid";

    /// <summary>Microsoft Entra tenant identifier claim.</summary>
    public const string TenantObjectId = "tid";
}
