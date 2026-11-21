using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Roles;

/// <summary>
/// One of the eight specialised agent roles as a contract rather than a class hierarchy (<c>WI-0031</c>): the role, the
/// name the platform knows it by, the instruction it is given on every turn, and the read tools it may call.
/// </summary>
/// <remarks>
/// A prompt is a contract because it is stored, fingerprinted and testable: the turn's request digest covers the system
/// prompt, so an explanation can always be traced to the exact instruction that produced it (<c>DEC-036</c>). The tools
/// are a list of names, not a capability object, and the registry is the authority on which names exist — a contract that
/// names a tool nobody registered simply gets a refusal, which is the same answer a write gets.
/// </remarks>
public sealed record AgentRoleContract
{
    /// <summary>Role this contract describes.</summary>
    public required PiqAgentRole Role { get; init; }

    /// <summary>Name the platform knows the role by, matching its default agent identity.</summary>
    public required string Name { get; init; }

    /// <summary>One line saying what the role is for, for a log or a list of agents.</summary>
    public required string Purpose { get; init; }

    /// <summary>
    /// The instruction the role runs under. Every contract states the platform rule and the prohibitions, so no role can
    /// be added without them.
    /// </summary>
    public required string SystemPrompt { get; init; }

    /// <summary>Names of the read tools this role may call; empty means it answers from the evidence in the request.</summary>
    public IReadOnlyList<string> ToolNames { get; init; } = [];

    /// <summary>Whether this role may call the named tool.</summary>
    /// <param name="toolName">Tool name from a call.</param>
    /// <returns><c>true</c> when the contract names it.</returns>
    public bool MayCall(string? toolName) =>
        !string.IsNullOrWhiteSpace(toolName) &&
        ToolNames.Contains(toolName, StringComparer.OrdinalIgnoreCase);
}
