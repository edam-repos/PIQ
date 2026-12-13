namespace PIQ.Client.Shared;

/// <summary>
/// One ticker group as the client binds it (<c>WAVE-4.16</c>, <c>WI-0273</c>): a name, a lifecycle state and the tracked
/// tickers it holds. A group is a named set of tickers — no positions, no weights, no capital (<c>DEC-106</c>).
/// </summary>
/// <param name="GroupId">Group identity.</param>
/// <param name="Name">The name the analyst gave it.</param>
/// <param name="Description">What it is for.</param>
/// <param name="State"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
/// <param name="CreatedBy">Principal that created it.</param>
/// <param name="CreatedAt">Instant it was created.</param>
/// <param name="MemberOpportunityIds">The tracked tickers it holds.</param>
/// <param name="RetiredReason">Why it was retired, when it was.</param>
public sealed record TickerGroup(
    Guid GroupId,
    string Name,
    string Description,
    string State,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<Guid> MemberOpportunityIds,
    string? RetiredReason);

/// <summary>The body of a create or rename request.</summary>
/// <param name="Name">The group's name.</param>
/// <param name="Description">What it is for.</param>
public sealed record TickerGroupBody(string Name, string? Description);

/// <summary>The body of an add-member request.</summary>
/// <param name="OpportunityId">The tracked ticker to add.</param>
public sealed record TickerGroupMemberBody(Guid OpportunityId);

/// <summary>The body of a lifecycle change.</summary>
/// <param name="State"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
/// <param name="Reason">Why, required when retiring.</param>
public sealed record TickerGroupStateBody(string State, string? Reason);
