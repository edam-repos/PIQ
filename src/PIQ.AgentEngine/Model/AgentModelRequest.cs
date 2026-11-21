using System.Globalization;
using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Model;

/// <summary>
/// One request to whatever answers for an agent: the role that is thinking, the instruction it was given and the
/// recorded evidence its answer will be attached to.
/// </summary>
/// <remarks>
/// <para>
/// The request is the whole contract between PIQ and a model provider (<c>DEC-046</c>): the runtime may be a
/// deterministic stub, Microsoft Agent Framework or anything else, and it sees nothing but this record. There is no
/// field for a score, a position or an order — an agent cannot ask a model to set a number because the request has no
/// place to put the instruction.
/// </para>
/// <para>
/// <see cref="EvidenceFingerprint"/> names the fact the answer explains, so the explanation travels with the number
/// it explains rather than next to it (<c>DEC-036</c>). <see cref="Fingerprint"/> hashes the ask and never the clock.
/// </para>
/// </remarks>
public sealed record AgentModelRequest
{
    /// <summary>Agent role the turn runs as.</summary>
    public required PiqAgentRole Role { get; init; }

    /// <summary>Role instruction: what the agent is for, and what it may not claim.</summary>
    public string SystemPrompt { get; init; } = string.Empty;

    /// <summary>The question, restated over recorded evidence by the caller; never a request to compute a score.</summary>
    public required string Input { get; init; }

    /// <summary>
    /// Fingerprint of the recorded fact this answer explains — an assessment, a health score, an attribution. Empty
    /// when the answer explains nothing recorded, which a caller should be able to justify.
    /// </summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Opportunity the turn is about, when it is about one.</summary>
    public Guid? OpportunityId { get; init; }

    /// <summary>
    /// Highest temperature the platform will accept for this turn. The ceiling comes from configuration
    /// (<c>PIQ:Agents:TemperatureCeiling</c>, lowered per role), never from the prompt, so a prompt cannot make the
    /// model more creative than its role was allowed to be.
    /// </summary>
    public decimal TemperatureCeiling { get; init; }

    /// <summary>Bound on the answer's length; a turn that cannot finish inside it is a configuration question.</summary>
    public int MaxOutputTokens { get; init; } = 1024;

    /// <summary>
    /// Digest of the whole ask — role, prompt, input, evidence, opportunity, ceiling and bound. Deliberately excludes
    /// the clock: the same ask must hash the same on a replay (<c>DEC-039</c>).
    /// </summary>
    public string Fingerprint => AgentFingerprint.Digest(
        string.Create(
            CultureInfo.InvariantCulture,
            $"agent-model-request|{Role}|{SystemPrompt}|{Input}|{EvidenceFingerprint}|{OpportunityId?.ToString("N") ?? "none"}|{TemperatureCeiling:0.####}|{MaxOutputTokens}"));
}
