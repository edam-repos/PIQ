using PIQ.AgentEngine.Roles;

namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// The middleware every agent tool call passes through (<c>WI-0032</c>, <c>WI-0031</c>). It is the only way a tool is
/// reached, and it refuses in four cases: a name that states a write, a name no toolbox holds, a tool the calling role's
/// contract does not name, and an answer that reports evidence without the fingerprint of what it read.
/// </summary>
/// <remarks>
/// <para>
/// <b>Where the guardrail lives.</b> Not in a prompt and not in a role's instructions — an instruction is a suggestion
/// to a model, and the platform's non-goals are not suggestions. It lives at the one boundary a tool call must cross,
/// so an agent that ignores every instruction still cannot set a score, because the call never reaches a tool that
/// could.
/// </para>
/// <para>
/// <b>What a refusal does not do.</b> It does not throw. A refused call is a <see cref="AgentToolResult"/> the role loop
/// can hand back to the model (or record in its turn's detail), because "you may not do that" is a fact worth telling
/// the agent, and an exception would end the turn as a failure instead.
/// </para>
/// </remarks>
public sealed class GuardrailedAgentToolRunner
{
    private readonly IAgentToolbox _toolbox;
    private readonly IAgentRoleCatalog _roles;

    /// <summary>Creates the runner over the toolbox it fronts.</summary>
    /// <param name="toolbox">The only tools an agent may reach.</param>
    /// <param name="roles">The role contracts, which decide which of those tools each role may call.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public GuardrailedAgentToolRunner(IAgentToolbox toolbox, IAgentRoleCatalog roles)
    {
        ArgumentNullException.ThrowIfNull(toolbox);
        ArgumentNullException.ThrowIfNull(roles);

        _toolbox = toolbox;
        _roles = roles;
    }

    /// <summary>Runs one tool call, or refuses it with the rule it would have broken.</summary>
    /// <param name="call">The call to run.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tool's result, or a refusal that names the rule.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="call"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The calling role has no contract.</exception>
    public async ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        // The second lock, before the first is consulted: a registered tool that states a write is still refused, so a
        // mistake in the composition root cannot become a writable agent.
        if (AgentGuardrail.IsWriteShaped(call.ToolName))
        {
            return AgentToolResult.Refused(call, AgentGuardrail.WriteRefusal(call.ToolName));
        }

        // A name the toolbox does not hold cannot be run, and the toolbox is where the rule about the closed world is
        // written: it answers with a refusal naming the rule, so the message lives in one place.
        if (!_toolbox.ToolNames.Contains(call.ToolName, StringComparer.OrdinalIgnoreCase))
        {
            return await _toolbox.ReadAsync(call, cancellationToken).ConfigureAwait(false);
        }

        // A role may call the tools its contract names, and no others: the News Analyst does not read the thesis, and a
        // role cannot borrow another's reach by naming its tool.
        var contract = _roles.Get(call.RequestedBy);

        if (!contract.MayCall(call.ToolName))
        {
            return AgentToolResult.Refused(
                call,
                $"Refused: {contract.Name} may not call '{call.ToolName}'. Its contract names {DescribeTools(contract.ToolNames)}.");
        }

        var result = await _toolbox.ReadAsync(call, cancellationToken).ConfigureAwait(false);

        // An answer has to point at the record it read. "Nothing was found" is a different sentence and does not need a
        // fingerprint of an absent row.
        if (result.Outcome == AgentToolOutcome.Answered &&
            string.IsNullOrWhiteSpace(result.EvidenceFingerprint))
        {
            return AgentToolResult.Refused(call, AgentGuardrail.UngroundedRefusal(call.ToolName));
        }

        return result;
    }

    private static string DescribeTools(IReadOnlyList<string> toolNames) =>
        toolNames.Count == 0 ? "no tools at all" : string.Join(", ", toolNames);
}
