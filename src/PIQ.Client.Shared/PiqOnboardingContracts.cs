namespace PIQ.Client.Shared;

/// <summary>The onboarding request body (<c>WAVE-3.19</c>, <c>DEC-144</c>).</summary>
/// <param name="Symbol">Ticker the analyst wants to track.</param>
public sealed record OnboardOpportunityRequest(string Symbol);

/// <summary>
/// What the onboarding route recorded, as the platform answered it (<c>WAVE-3.19</c>, <c>DEC-144</c>). The route resolves
/// the symbol through the configured market-data provider and records it through the single ingestion path; the note
/// carries the platform's own reason when a series was not read or a refusal ended the call.
/// </summary>
/// <param name="OpportunityId">The tracked canonical opportunity.</param>
/// <param name="Symbol">The normalised symbol.</param>
/// <param name="BarsRecorded">Daily sessions the best-effort backfill inserted.</param>
/// <param name="Note">The platform's reason, when there is one.</param>
public sealed record OnboardedOpportunity(
    Guid OpportunityId,
    string Symbol,
    int BarsRecorded,
    string? Note);
