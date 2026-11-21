using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Roles;

/// <summary>
/// Default <see cref="IAgentRoleCatalog"/> over <see cref="AgentRoleContracts.All"/> (<c>WI-0031</c>).
/// </summary>
/// <remarks>
/// The constructor refuses a duplicate, a second contract for one role or a contract naming no tool rather than letting
/// the executor and the guardrail disagree about what a role is. The catalog is immutable once built, so two turns of the
/// same role can never see two different prompts.
/// </remarks>
public sealed class AgentRoleCatalog : IAgentRoleCatalog
{
    private readonly Dictionary<PiqAgentRole, AgentRoleContract> _contracts;

    /// <summary>Creates the catalog over the supplied contracts.</summary>
    /// <param name="contracts">One contract per role; the eight defaults when none is supplied.</param>
    /// <exception cref="ArgumentNullException"><paramref name="contracts"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// A contract names no agent, names no purpose or prompt, appears twice for one role, or lists a tool twice.
    /// </exception>
    public AgentRoleCatalog(IEnumerable<AgentRoleContract>? contracts = null)
    {
        var supplied = contracts ?? AgentRoleContracts.All;

        _contracts = new Dictionary<PiqAgentRole, AgentRoleContract>();

        foreach (var contract in supplied)
        {
            ArgumentNullException.ThrowIfNull(contract);
            ArgumentException.ThrowIfNullOrWhiteSpace(contract.Name, nameof(contracts));
            ArgumentException.ThrowIfNullOrWhiteSpace(contract.Purpose, nameof(contracts));
            ArgumentException.ThrowIfNullOrWhiteSpace(contract.SystemPrompt, nameof(contracts));

            if (contract.ToolNames.Count != contract.ToolNames.Distinct(StringComparer.OrdinalIgnoreCase).Count())
            {
                throw new ArgumentException(
                    $"The contract for {contract.Role} names the same tool twice; a role either may call a tool or it may not.",
                    nameof(contracts));
            }

            if (!_contracts.TryAdd(contract.Role, contract))
            {
                throw new ArgumentException(
                    $"Two contracts describe {contract.Role}; a role has one instruction, not two.",
                    nameof(contracts));
            }
        }

        Contracts = _contracts.Values
            .OrderBy(contract => contract.Role)
            .ToArray();
    }

    /// <summary>The catalog the platform ships: the eight Phase 1 roles.</summary>
    public static AgentRoleCatalog Default { get; } = new();

    /// <inheritdoc />
    public IReadOnlyList<AgentRoleContract> Contracts { get; }

    /// <inheritdoc />
    public AgentRoleContract Get(PiqAgentRole role) =>
        _contracts.TryGetValue(role, out var contract)
            ? contract
            : throw new ArgumentOutOfRangeException(
                nameof(role),
                role,
                "No agent role contract is known for this role, so no instruction or tool set can be attached to its turn.");
}
