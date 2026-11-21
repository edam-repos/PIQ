using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Roles;

/// <summary>
/// Lookup of the eight role contracts (<c>WI-0031</c>). A seam rather than a static call so a host or a test can tighten a
/// prompt, narrow a role's tools or add a role without editing the executor that attaches it.
/// </summary>
public interface IAgentRoleCatalog
{
    /// <summary>Every contract the catalog holds, one per role.</summary>
    IReadOnlyList<AgentRoleContract> Contracts { get; }

    /// <summary>Returns the contract for a role.</summary>
    /// <param name="role">Role to resolve.</param>
    /// <returns>The contract.</returns>
    /// <exception cref="ArgumentOutOfRangeException">No contract is known for the role.</exception>
    AgentRoleContract Get(PiqAgentRole role);
}
