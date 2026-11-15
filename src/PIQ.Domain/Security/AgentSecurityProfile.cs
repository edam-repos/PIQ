namespace PIQ.Domain.Security;

/// <summary>
/// Identity, permissions and scope of a PIQ agent treated as a first-class security principal
/// (PIQ 06, §3.4 - Agent Identity Management).
/// </summary>
public sealed record AgentSecurityProfile
{
    /// <summary>Unique security name of the agent identity.</summary>
    public required string AgentName { get; init; }

    /// <summary>Role the agent fulfils within the platform.</summary>
    public required PiqAgentRole Role { get; init; }

    /// <summary>Stable principal identifier derived from the agent name.</summary>
    public required Guid PrincipalId { get; init; }

    /// <summary>Capabilities granted to the agent.</summary>
    public IReadOnlyList<string> Capabilities { get; init; } = [];

    /// <summary>Capabilities explicitly denied to the agent.</summary>
    public IReadOnlyList<string> DeniedCapabilities { get; init; } = PiqCapabilities.AgentDenied;
}
