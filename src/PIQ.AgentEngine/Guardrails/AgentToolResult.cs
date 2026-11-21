using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Guardrails;

/// <summary>How a tool call ended.</summary>
public enum AgentToolOutcome
{
    /// <summary>The tool read something and answered with the evidence it read.</summary>
    Answered = 0,

    /// <summary>The tool looked and found nothing; that is an answer, not a refusal, and it carries no fingerprint of an absent record.</summary>
    NotFound = 1,

    /// <summary>The call was refused — a write-shaped name, an unregistered tool, or an answer with no evidence behind it.</summary>
    Refused = 2,
}

/// <summary>
/// What a tool call produced: evidence with the fingerprint of what was read, a recorded "nothing found", or a refusal
/// that names the rule (<c>WI-0032</c>).
/// </summary>
/// <remarks>
/// An <see cref="AgentToolOutcome.Answered"/> result must carry the fingerprint of what it read, and the guardrail
/// refuses it otherwise: an explanation of a number nobody can point at is the statistical fabrication the rule exists
/// to prevent. A <see cref="AgentToolOutcome.NotFound"/> needs no fingerprint — there is no record to fingerprint, and
/// inventing one would be worse than saying nothing was found.
/// </remarks>
public sealed record AgentToolResult
{
    /// <summary>How the call ended.</summary>
    public required AgentToolOutcome Outcome { get; init; }

    /// <summary>Tool the result belongs to.</summary>
    public required string ToolName { get; init; }

    /// <summary>Why the call was refused, or why nothing was found; empty on an answer.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>What the tool read, one line each; empty when nothing was read.</summary>
    public IReadOnlyList<string> Evidence { get; init; } = [];

    /// <summary>Fingerprint of the recorded facts the evidence came from; required on an answer (<c>DEC-039</c>).</summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Conversation the call belonged to.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>Role that asked for the call.</summary>
    public required PiqAgentRole RequestedBy { get; init; }

    /// <summary>Whether the call was refused.</summary>
    public bool IsRefused => Outcome == AgentToolOutcome.Refused;

    /// <summary>A tool read something and reports the evidence and its fingerprint.</summary>
    /// <param name="call">The call being answered.</param>
    /// <param name="evidence">What was read, one line each.</param>
    /// <param name="evidenceFingerprint">Fingerprint of the recorded facts the evidence came from.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static AgentToolResult Answered(
        AgentToolCall call,
        IReadOnlyList<string> evidence,
        string evidenceFingerprint)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(evidence);

        return new AgentToolResult
        {
            Outcome = AgentToolOutcome.Answered,
            ToolName = call.ToolName,
            Evidence = evidence,
            EvidenceFingerprint = evidenceFingerprint,
            CorrelationId = call.CorrelationId,
            RequestedBy = call.RequestedBy,
        };
    }

    /// <summary>A tool looked and found nothing to read.</summary>
    /// <param name="call">The call being answered.</param>
    /// <param name="reason">What was looked for and was not there.</param>
    /// <returns>The answer, with no fingerprint of an absent record.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static AgentToolResult NotFound(AgentToolCall call, string reason)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new AgentToolResult
        {
            Outcome = AgentToolOutcome.NotFound,
            ToolName = call.ToolName,
            Reason = reason,
            CorrelationId = call.CorrelationId,
            RequestedBy = call.RequestedBy,
        };
    }

    /// <summary>A call that may not run, with the rule it would have broken.</summary>
    /// <param name="call">The call being refused.</param>
    /// <param name="reason">Why it was refused, naming the rule.</param>
    /// <returns>The refusal.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static AgentToolResult Refused(AgentToolCall call, string reason)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new AgentToolResult
        {
            Outcome = AgentToolOutcome.Refused,
            ToolName = call.ToolName,
            Reason = reason,
            CorrelationId = call.CorrelationId,
            RequestedBy = call.RequestedBy,
        };
    }
}
