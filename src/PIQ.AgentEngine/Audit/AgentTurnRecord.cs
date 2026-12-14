using PIQ.Domain.Security;

namespace PIQ.AgentEngine.Audit;

/// <summary>How one agent turn ended.</summary>
public enum AgentTurnOutcome
{
    /// <summary>The model answered and the answer was recorded.</summary>
    Completed = 0,

    /// <summary>The turn did not produce an answer: the client threw, or the turn overran its timeout.</summary>
    Failed = 1,

    /// <summary>The engine is disabled (<c>PIQ:Agents:Enabled</c>) and no model was consulted.</summary>
    Refused = 2,

    /// <summary>The caller cancelled the turn; the cancellation was recorded and then propagated.</summary>
    Cancelled = 3,
}

/// <summary>
/// One row per agent turn: which role ran, what answered, which evidence was read and which explanation came out
/// (<c>WI-0030</c>; decided before any agent code, per the <c>WAVE-1.5</c> kickoff).
/// </summary>
/// <remarks>
/// This is the record that makes "which explanation explained which number" answerable forever, exactly as an
/// assessment row makes "which evidence produced this score" answerable (<c>DEC-036</c>, <c>DEC-039</c>). The
/// fingerprints hash the ask, the answer and the evidence, never the clock; the clock appears only as
/// <see cref="StartedAtUtc"/> and <see cref="DurationMilliseconds"/>, which are facts about the turn rather than inputs
/// to an identity.
/// </remarks>
public sealed record AgentTurnRecord
{
    /// <summary>Identity of this turn record.</summary>
    public required Guid TurnId { get; init; }

    /// <summary>Conversation the turn belongs to; the same correlation its request and reply carry.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>Role that ran the turn — the recipient of the request.</summary>
    public required PiqAgentRole Role { get; init; }

    /// <summary>Role that raised the request the turn answered.</summary>
    public required PiqAgentRole Sender { get; init; }

    /// <summary>Identifier of the model client that answered, or of the configured one when nothing answered.</summary>
    public required string ModelId { get; init; }

    /// <summary>Digest of the ask the model received.</summary>
    public required string RequestFingerprint { get; init; }

    /// <summary>Digest of the answer; empty when the turn produced none.</summary>
    public string ResponseFingerprint { get; init; } = string.Empty;

    /// <summary>
    /// The explanation the turn produced, or empty when it produced none (<c>WAVE-6.1</c>, <c>WI-0306</c>). This is the text a
    /// reader reads in the agent drawer; the fingerprints identify it, and this field is the answer itself.
    /// </summary>
    public string AnswerText { get; init; } = string.Empty;

    /// <summary>Fingerprint of the recorded fact the answer explains; empty when it explains nothing recorded.</summary>
    public string EvidenceFingerprint { get; init; } = string.Empty;

    /// <summary>Opportunity the turn was about, when it was about one.</summary>
    public Guid? OpportunityId { get; init; }

    /// <summary>How the turn ended.</summary>
    public required AgentTurnOutcome Outcome { get; init; }

    /// <summary>Why the turn ended the way it did; empty on <see cref="AgentTurnOutcome.Completed"/>.</summary>
    public string Detail { get; init; } = string.Empty;

    /// <summary>Instant the turn started, read from the platform clock so a test can pin it.</summary>
    public required DateTimeOffset StartedAtUtc { get; init; }

    /// <summary>Wall-clock duration of the turn in milliseconds.</summary>
    public required double DurationMilliseconds { get; init; }

    /// <summary>Whether the turn produced an explanation that was recorded.</summary>
    public bool IsCompleted => Outcome == AgentTurnOutcome.Completed;
}
