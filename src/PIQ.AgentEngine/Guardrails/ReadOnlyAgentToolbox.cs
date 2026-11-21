namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// Default <see cref="IAgentToolbox"/>: a name-to-read-tool registry and nothing else (<c>WI-0032</c>).
/// </summary>
/// <remarks>
/// Registration is exhaustive and duplicate-free: two tools sharing a name would make "which one answered" a question
/// about dictionary order, so the constructor refuses the pair instead of quietly replacing one with the other. A name
/// nobody registered is refused with the rule that explains it, which is what an agent asking for
/// <c>Orders.Place</c> or <c>OpportunityMetrics.Assess</c> receives.
/// </remarks>
public sealed class ReadOnlyAgentToolbox : IAgentToolbox
{
    private readonly Dictionary<string, IAgentReadTool> _tools;

    /// <summary>Builds the registry from the tools the composition root supplied.</summary>
    /// <param name="tools">Every tool an agent may use; an empty collection is a valid, entirely read-only engine.</param>
    /// <exception cref="ArgumentNullException"><paramref name="tools"/> is null.</exception>
    /// <exception cref="ArgumentException">A tool has a blank name, or two tools share one.</exception>
    public ReadOnlyAgentToolbox(IEnumerable<IAgentReadTool> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);

        _tools = new Dictionary<string, IAgentReadTool>(StringComparer.OrdinalIgnoreCase);

        foreach (var tool in tools)
        {
            ArgumentNullException.ThrowIfNull(tool);
            ArgumentException.ThrowIfNullOrWhiteSpace(tool.Name, nameof(tools));

            if (!_tools.TryAdd(tool.Name, tool))
            {
                throw new ArgumentException(
                    $"Two agent tools are registered as '{tool.Name}'; a toolbox that answers by name cannot hold both.",
                    nameof(tools));
            }
        }

        ToolNames = _tools.Keys
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ToolNames { get; }

    /// <inheritdoc />
    public ValueTask<AgentToolResult> ReadAsync(
        AgentToolCall call,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (string.IsNullOrWhiteSpace(call.ToolName) || !_tools.TryGetValue(call.ToolName, out var tool))
        {
            return ValueTask.FromResult(AgentToolResult.Refused(
                call,
                $"No agent tool is registered as '{call.ToolName}', and none can be: every tool in this toolbox reads. {AgentGuardrail.Rule}"));
        }

        return tool.ReadAsync(call, cancellationToken);
    }
}
