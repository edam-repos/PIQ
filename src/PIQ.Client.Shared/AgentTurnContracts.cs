namespace PIQ.Client.Shared;

/// <summary>
/// One recorded agent turn as the drawer reads it (<c>WAVE-6.1</c>, <c>WI-0306</c>): which role ran, what it answered, which evidence
/// it explains and how the turn ended.
/// </summary>
/// <param name="TurnId">The turn's identity.</param>
/// <param name="CorrelationId">Conversation the turn belongs to.</param>
/// <param name="Role">Role that ran the turn.</param>
/// <param name="Sender">Role that raised the request.</param>
/// <param name="ModelId">Model client that answered, or the configured one when nothing answered.</param>
/// <param name="Outcome"><c>Completed</c>, <c>Failed</c>, <c>Refused</c> or <c>Cancelled</c>.</param>
/// <param name="Detail">Why the turn ended as it did.</param>
/// <param name="AnswerText">The explanation the turn produced, or empty when it produced none.</param>
/// <param name="RequestFingerprint">Digest of the ask.</param>
/// <param name="ResponseFingerprint">Digest of the answer; empty when there was none.</param>
/// <param name="EvidenceFingerprint">Digest of the recorded fact the answer explains; empty when none.</param>
/// <param name="OpportunityId">Opportunity the turn was about, when it was about one.</param>
/// <param name="StartedAtUtc">When the turn started.</param>
/// <param name="DurationMilliseconds">How long it took.</param>
public sealed record AgentTurnModel(
    Guid TurnId,
    Guid CorrelationId,
    string Role,
    string Sender,
    string ModelId,
    string Outcome,
    string Detail,
    string AnswerText,
    string RequestFingerprint,
    string ResponseFingerprint,
    string EvidenceFingerprint,
    Guid? OpportunityId,
    DateTimeOffset StartedAtUtc,
    double DurationMilliseconds);

/// <summary>The recorded turns a reader sees, newest first, with the note that says what they are (<c>WI-0306</c>).</summary>
/// <param name="Turns">The turns, newest first; empty when none is recorded.</param>
/// <param name="Note">What the read is, and what it is not.</param>
public sealed record AgentTurnPage(IReadOnlyList<AgentTurnModel> Turns, string Note);
