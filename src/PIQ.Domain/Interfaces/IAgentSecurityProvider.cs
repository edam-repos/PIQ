using PIQ.Domain.Security;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Agent identity management contract (PIQ 06, §3.4). Agents are first-class security principals
/// with their own identity, permissions, scope and audit traceability.
/// </summary>
public interface IAgentSecurityProvider
{
    /// <summary>All agent security profiles provisioned by the provider.</summary>
    IReadOnlyList<AgentSecurityProfile> GetAgentProfiles();

    /// <summary>Returns the profile for the supplied role, or <c>null</c> when the role is unknown.</summary>
    /// <param name="role">Agent role to resolve.</param>
    AgentSecurityProfile? FindAgentProfile(PiqAgentRole role);

    /// <summary>Resolves the canonical principal for an agent identity.</summary>
    /// <param name="role">Agent role to resolve.</param>
    /// <param name="cancellationToken">Cancellation token for the lookup.</param>
    Task<SecurityPrincipal?> GetAgentPrincipalAsync(
        PiqAgentRole role,
        CancellationToken cancellationToken = default);

    /// <summary>Authenticates an agent using its platform credential.</summary>
    /// <param name="agentToken">Platform credential issued to the agent identity.</param>
    /// <param name="cancellationToken">Cancellation token for the authentication call.</param>
    Task<AuthenticationResult> AuthenticateAgentAsync(
        string agentToken,
        CancellationToken cancellationToken = default);
}
