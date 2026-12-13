namespace PIQ.Client.Shared;

/// <summary>
/// One ticker a group holds, as the client binds it (<c>WAVE-4.16-Refinement</c>, <c>WI-0285</c>): the identifier the
/// membership routes take, the symbol and the company name. The name is what makes the picker readable — "Microsoft" is
/// easier to find and to trust than "MSFT".
/// </summary>
/// <param name="OpportunityId">Canonical identifier of the tracked ticker.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="CompanyName">The company's expanded name.</param>
public sealed record TickerGroupMember(Guid OpportunityId, string Symbol, string CompanyName);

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
/// <param name="Members">The tracked tickers it holds, with their symbols and names.</param>
/// <param name="RetiredReason">Why it was retired, when it was.</param>
public sealed record TickerGroup(
    Guid GroupId,
    string Name,
    string Description,
    string State,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<TickerGroupMember> Members,
    string? RetiredReason)
{
    /// <summary>The members' identifiers, for the callers that only need to ask "is this ticker in it".</summary>
    public IReadOnlyList<Guid> MemberOpportunityIds => Members.Select(member => member.OpportunityId).ToArray();

    /// <summary>How many tickers the group holds.</summary>
    public int MemberCount => Members.Count;
}

/// <summary>The body of a create or rename request.</summary>
/// <param name="Name">The group's name.</param>
/// <param name="Description">What it is for.</param>
public sealed record TickerGroupBody(string Name, string? Description);

/// <summary>The body of an add-member request.</summary>
/// <param name="OpportunityId">The tracked ticker to add.</param>
public sealed record TickerGroupMemberBody(Guid OpportunityId);

/// <summary>
/// The body of a membership replace (<c>WAVE-4.18</c>, <c>DEC-182</c>): every ticker the group should hold.
/// </summary>
/// <param name="OpportunityIds">The tickers the group should hold; an empty list empties it.</param>
public sealed record TickerGroupMembersBody(IReadOnlyList<Guid> OpportunityIds);

/// <summary>The body of a lifecycle change.</summary>
/// <param name="State"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
/// <param name="Reason">Why, required when retiring.</param>
public sealed record TickerGroupStateBody(string State, string? Reason);

