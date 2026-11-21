namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// The middleware every agent tool call passes through (<c>WI-0032</c>). It is the only way a tool is reached, and it
/// refuses in three cases: a name that states a write, a name no toolbox holds, and an answer that reports evidence
/// without the fingerprint of what it read.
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

    /// <summary>Creates the runner over the toolbox it fronts.</summary>
    /// <param name="toolbox">The only tools an agent may reach.</param>
    /// <exception cref="ArgumentNullException"><paramref name="toolbox"/> is null.</exception>
    public GuardrailedAgentToolRunner(IAgentToolbox toolbox)
    {
        ArgumentNullException.ThrowIfNull(toolbox);

        _toolbox = toolbox;
    }

    /// <summary>Runs one tool call, or refuses it with the rule it would have broken.</summary>
    /// <param name="call">The call to run.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tool's result, or a refusal that names the rule.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="call"/> is null.</exception>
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
}
