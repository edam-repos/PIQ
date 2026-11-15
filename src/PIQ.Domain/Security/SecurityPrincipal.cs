using System.Collections.ObjectModel;

namespace PIQ.Domain.Security;

/// <summary>
/// An authenticated security principal: the single representation of a human user, an agent,
/// a service or a connector identity after authentication (PIQ 06, §3.4-§3.6).
/// </summary>
public sealed record SecurityPrincipal
{
    private static readonly IReadOnlySet<string> EmptyCapabilities =
        new ReadOnlySet<string>(new HashSet<string>(StringComparer.Ordinal));

    /// <summary>Stable identifier for the principal.</summary>
    public Guid PrincipalId { get; init; }

    /// <summary>Display or security name of the principal.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Kind of principal.</summary>
    public SecurityPrincipalType PrincipalType { get; init; }

    /// <summary>Tenant the principal is bound to.</summary>
    public string TenantId { get; init; } = string.Empty;

    /// <summary>Subscription tier under which the principal operates.</summary>
    public SubscriptionLevel Subscription { get; init; } = SubscriptionLevel.Developer;

    /// <summary>Capabilities explicitly granted to the principal.</summary>
    public IReadOnlySet<string> Capabilities { get; init; } = EmptyCapabilities;

    /// <summary>Capabilities explicitly denied to the principal; denial always wins.</summary>
    public IReadOnlySet<string> DeniedCapabilities { get; init; } = EmptyCapabilities;

    /// <summary>Agent role when the principal is one of the eight PIQ agents.</summary>
    public PiqAgentRole? AgentRole { get; init; }

    /// <summary>Originating principal name when this identity is acting through delegation (PIQ 06, §3.8).</summary>
    public string? DelegatedFrom { get; init; }

    /// <summary>True when the principal carries a resolved, non-empty identity.</summary>
    public bool IsAuthenticated => PrincipalId != Guid.Empty;

    /// <summary>True when the principal holds the capability and it is not explicitly denied.</summary>
    /// <param name="capability">Capability name, for example <see cref="PiqCapabilities.ThesisModify"/>.</param>
    public bool HasCapability(string capability)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(capability);

        if (DeniedCapabilities.Contains(capability))
        {
            return false;
        }

        return Capabilities.Contains(capability);
    }

    /// <summary>Anonymous principal used for unauthenticated callers.</summary>
    public static SecurityPrincipal Anonymous { get; } = new()
    {
        PrincipalId = Guid.Empty,
        Name = "anonymous",
        PrincipalType = SecurityPrincipalType.Anonymous,
        TenantId = string.Empty,
    };
}
