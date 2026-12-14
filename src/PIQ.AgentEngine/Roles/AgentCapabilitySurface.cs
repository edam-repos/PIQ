using System.Globalization;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Roles;

/// <summary>One role's declared tools, and which of them the platform's toolbox does not actually hold (<c>WAVE-6.1</c>, <c>WI-0308</c>).</summary>
/// <param name="Role">Role the contract is for.</param>
/// <param name="Name">Human name of the role.</param>
/// <param name="Purpose">What the role is for.</param>
/// <param name="Tools">Tool names the contract declares.</param>
/// <param name="UnavailableTools">Declared names the toolbox does not hold; empty when the contract and the surface agree.</param>
public sealed record AgentRoleSurface(
    PiqAgentRole Role,
    string Name,
    string Purpose,
    IReadOnlyList<string> Tools,
    IReadOnlyList<string> UnavailableTools);

/// <summary>
/// What the role contracts declare beside what the guardrail actually allows (<c>WAVE-6.1</c>, <c>WI-0308</c>, <c>DEC-099</c>).
/// </summary>
/// <param name="Roles">One entry per role, in catalog order.</param>
/// <param name="AvailableTools">Every tool the platform's toolbox holds.</param>
/// <param name="UnavailableTools">Every name a contract declares that the toolbox does not hold; empty when the two agree.</param>
/// <param name="IsConsistent">Whether every declared tool is one the toolbox holds.</param>
/// <param name="Note">What the reconciliation found, in the platform's words.</param>
public sealed record AgentSurfaceReconciliation(
    IReadOnlyList<AgentRoleSurface> Roles,
    IReadOnlyList<string> AvailableTools,
    IReadOnlyList<string> UnavailableTools,
    bool IsConsistent,
    string Note);

/// <summary>
/// Reconciles a role's declared tools with the closed toolbox (<c>WAVE-6.1</c>, <c>WI-0308</c>): the contracts may ask only for what
/// the surface holds, so a role can never name a write-shaped tool and have it routed.
/// </summary>
/// <remarks>
/// <para>
/// <b>Two lists that must not drift.</b> The role contract says what a role is allowed to ask for; the toolbox says what any agent may
/// run. The guardrail refuses everything outside the toolbox, so a declared-but-unavailable name is not a capability — it is a
/// contract bug, and this reconciliation reports it rather than letting the role ask for something it can never receive.
/// </para>
/// <para>
/// <b>The surface is read-only by construction.</b> Every tool the toolbox holds is an <see cref="Guardrails.IAgentReadTool"/>; the
/// reconciliation therefore proves the declared surface is a subset of a read-only set, which is the boundary <c>DEC-099</c> states.
/// </para>
/// </remarks>
public static class AgentCapabilitySurface
{
    /// <summary>Reconciles every role of a catalog against the tools the platform holds.</summary>
    /// <param name="catalog">The role contracts.</param>
    /// <param name="availableTools">Tool names the toolbox holds.</param>
    /// <returns>One entry per role, the union of unavailable names, and the verdict.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static AgentSurfaceReconciliation Reconcile(
        IAgentRoleCatalog catalog,
        IReadOnlyList<string> availableTools)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(availableTools);

        var available = new HashSet<string>(availableTools, StringComparer.Ordinal);
        var unavailable = new SortedSet<string>(StringComparer.Ordinal);

        var roles = catalog.Contracts
            .Select(contract =>
            {
                var missing = contract.ToolNames
                    .Where(name => !available.Contains(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                foreach (var name in missing)
                {
                    unavailable.Add(name);
                }

                return new AgentRoleSurface(contract.Role, contract.Name, contract.Purpose, contract.ToolNames, missing);
            })
            .ToArray();

        var union = unavailable.ToArray();
        var consistent = union.Length == 0;

        return new(
            roles,
            availableTools.ToArray(),
            union,
            consistent,
            consistent
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"Every declared tool of {roles.Length} role(s) is held by the read-only surface ({availableTools.Count} tool(s)): a role cannot ask for a write, because no writable tool exists.")
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"{union.Length} declared tool name(s) are not in the read-only surface: {string.Join(", ", union)}. A contract that names one is asking for a capability the guardrail refuses; the two lists must be reconciled before that role can use it."));
    }
}
