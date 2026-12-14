using PIQ.AgentEngine.Model;
using PIQ.AgentEngine.Runtime;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine;

/// <summary>
/// Configuration for the in-process agent engine (<c>PIQ:Agents</c>, <c>WAVE-1.5</c>).
/// </summary>
/// <remarks>
/// <para>
/// No secret lives here. A model provider key, when one is ever approved, arrives as <c>PIQ_AGENT_API_KEY</c> from the
/// environment through the <c>.env</c> placeholder pattern the host already uses for its connection strings
/// (<c>DEC-046</c>); this record carries the switch, the bound and the ceiling, none of which is a credential.
/// </para>
/// <para>
/// <see cref="Enabled"/> defaults to <c>false</c>: an agent surface that has no role contracts (<c>WI-0031</c>) and no
/// guardrail middleware (<c>WI-0032</c>) yet should not be answering turns because a host forgot to switch it off.
/// Development turns it on, exactly as the scheduler does.
/// </para>
/// </remarks>
public sealed class AgentOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PIQ:Agents";

    /// <summary>Envelopes one role's queue holds before its producers wait.</summary>
    public const int DefaultChannelCapacity = 64;

    /// <summary>How long one turn may take before it is recorded as a failure.</summary>
    public const int DefaultTurnTimeoutSeconds = 60;

    /// <summary>The platform's temperature ceiling; a role may lower it, never raise it.</summary>
    public const decimal DefaultTemperatureCeiling = 0.2m;

    /// <summary>How long one negotiation round may wait for its participants before the silent ones are ungrounded.</summary>
    public const int DefaultCollaborationTimeoutSeconds = 30;

    /// <summary>Whether the engine answers turns at all.</summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Whether the host drives the turn loop (<c>WAVE-6.1</c>, <c>WI-0305</c>). Defaults to <c>true</c> so an enabled engine is
    /// drained; a test host sets it off when it must own the bus itself (<c>PIQ:Agents:TurnLoop</c>).
    /// </summary>
    public bool TurnLoopEnabled { get; init; } = true;

    /// <summary>
    /// Identifier of the configured model client. Recorded on a turn that produced no answer, so the audit row still
    /// names what the platform was configured to ask.
    /// </summary>
    public string ModelClientId { get; init; } = DeterministicAgentModelClient.Identifier;

    /// <summary>Bound on every role's queue, from <c>PIQ:Agents:Channels:Capacity</c>.</summary>
    public int ChannelCapacity { get; init; } = DefaultChannelCapacity;

    /// <summary>Turn timeout, in seconds.</summary>
    public int TurnTimeoutSeconds { get; init; } = DefaultTurnTimeoutSeconds;

    /// <summary>How long one negotiation round waits for its participants, from <c>PIQ:Agents:CollaborationTimeoutSeconds</c>.</summary>
    public int CollaborationTimeoutSeconds { get; init; } = DefaultCollaborationTimeoutSeconds;

    /// <summary>Temperature ceiling applied to every role that does not name a stricter one.</summary>
    public decimal TemperatureCeiling { get; init; } = DefaultTemperatureCeiling;

    /// <summary>Window, in seconds, the per-role turn budget is measured over (<c>WI-0307</c>).</summary>
    public int TurnBudgetWindowSeconds { get; init; } = AgentTurnBudget.DefaultWindowSeconds;

    /// <summary>Turns a role may run per budget window, before a role tightens it.</summary>
    public int TurnBudgetTurns { get; init; } = AgentTurnBudget.DefaultTurnsPerWindow;

    /// <summary>Per-role allowances that tighten the default, from <c>PIQ:Agents:TurnBudget:Roles:&lt;Role&gt;</c>.</summary>
    public IReadOnlyDictionary<PiqAgentRole, int> RoleTurnBudgets { get; init; } =
        new Dictionary<PiqAgentRole, int>();

    /// <summary>Per-role ceilings, from <c>PIQ:Agents:TemperatureCeilings:&lt;Role&gt;</c>.</summary>
    public IReadOnlyDictionary<PiqAgentRole, decimal> RoleTemperatureCeilings { get; init; } =
        new Dictionary<PiqAgentRole, decimal>();

    /// <summary>
    /// The ceiling a turn for <paramref name="role"/> may use: the role's own value when it is configured and stricter
    /// than the platform's, otherwise the platform's. A per-role setting can only tighten the bound — a role
    /// configuration that raises it is a mistake, not a grant.
    /// </summary>
    /// <param name="role">Role the turn runs as.</param>
    /// <returns>The effective temperature ceiling, never negative.</returns>
    public decimal TemperatureCeilingFor(PiqAgentRole role)
    {
        var ceiling = RoleTemperatureCeilings.TryGetValue(role, out var roleCeiling) && roleCeiling < TemperatureCeiling
            ? roleCeiling
            : TemperatureCeiling;

        return Math.Max(0m, ceiling);
    }
}
