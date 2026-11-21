namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// A tool an agent may use (<c>WI-0032</c>). <b>Every</b> tool is a read.
/// </summary>
/// <remarks>
/// <para>
/// This interface is the guardrail's first lock, and it is structural rather than procedural: there is no member that
/// mutates anything, returns a persisted analytic value, or accepts an order. An agent cannot set a MOIF score or place
/// a trade through this surface because the surface has no shape in which to say so — the rule "analytics determine
/// facts; AI explains meaning" is a compile-time property of the type, not a sentence in a prompt
/// (<c>AGENTS.md</c> §4, <c>DEC-057</c>).
/// </para>
/// <para>
/// A tool answers with the evidence it read and the fingerprint of the record that evidence came from, so an
/// explanation can always be traced back to the number it describes (<c>DEC-036</c>).
/// </para>
/// </remarks>
public interface IAgentReadTool
{
    /// <summary>Name the agent calls the tool by; unique within a toolbox.</summary>
    string Name { get; }

    /// <summary>One line telling the reading agent what the tool is for.</summary>
    string Description { get; }

    /// <summary>Reads what the call asked for and reports the evidence.</summary>
    /// <param name="call">The call, including the arguments and the role that asked.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The evidence and its fingerprint, a recorded "nothing found", or a refusal.</returns>
    ValueTask<AgentToolResult> ReadAsync(AgentToolCall call, CancellationToken cancellationToken = default);
}
