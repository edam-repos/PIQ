using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Guardrails;

/// <summary>
/// One thing an agent asks the platform to do on its behalf: a named tool and the arguments it was given
/// (<c>WI-0032</c>).
/// </summary>
/// <remarks>
/// The call is a request, not an authority. It names the role that asked and the conversation it belongs to, so a
/// refusal can be attributed, and its arguments are strings because the guardrail treats them as opaque: nothing here
/// decides what an argument means, only whether the <em>tool</em> may run at all.
/// </remarks>
public sealed record AgentToolCall
{
    /// <summary>Name of the tool the agent asked for, as the runtime reported it.</summary>
    public required string ToolName { get; init; }

    /// <summary>Role that asked for the call.</summary>
    public required PiqAgentRole RequestedBy { get; init; }

    /// <summary>Conversation the call belongs to, so a refusal can be traced back to its turn.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>Arguments the tool was called with; opaque to the guardrail.</summary>
    public IReadOnlyDictionary<string, string> Arguments { get; init; } =
        new Dictionary<string, string>(StringComparer.Ordinal);
}
