namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// The registry of tools an agent may use, keyed by name (<c>WI-0032</c>).
/// </summary>
/// <remarks>
/// A toolbox is a closed world: it can execute a tool it holds and refuses every other name. Since everything it holds
/// is an <see cref="IAgentReadTool"/>, a name it does not hold is not a missing feature but the guardrail working — the
/// platform has no writable agent tool at all.
/// </remarks>
public interface IAgentToolbox
{
    /// <summary>Names of the tools this toolbox holds; the complete list of what an agent may do.</summary>
    IReadOnlyList<string> ToolNames { get; }

    /// <summary>Runs the named tool, or refuses the call because no such tool may be run.</summary>
    /// <param name="call">The call to route.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The tool's result, or the refusal that says why nothing ran.</returns>
    ValueTask<AgentToolResult> ReadAsync(AgentToolCall call, CancellationToken cancellationToken = default);
}
