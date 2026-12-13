namespace PIQ.Domain.Models;

/// <summary>
/// The lifecycle of a ticker group (<c>WAVE-4.15</c>, <c>WI-0270</c>): a group is <see cref="Active"/> while it is in use,
/// <see cref="Inactive"/> while it is kept but out of the way, and <see cref="Retired"/> when it is no longer needed — kept
/// for the record, offered nowhere.
/// </summary>
public enum TickerGroupState
{
    /// <summary>In use: it is offered wherever a group can be chosen.</summary>
    Active = 0,

    /// <summary>Kept but not offered: the group is paused, its members intact.</summary>
    Inactive = 1,

    /// <summary>No longer needed: read-only until restored, and offered nowhere.</summary>
    Retired = 2,
}

/// <summary>
/// A named set of tracked tickers (<c>WAVE-4.15</c>, <c>WI-0270</c>): the analyst's own grouping, many-to-many with the
/// opportunities it holds, with a state, an author and an audit.
/// </summary>
/// <remarks>
/// A group is **not** a portfolio: it has no positions, no weights and no capital (<c>DEC-106</c> stands). It exists so a
/// reader can work with "the four I follow" instead of the whole store, and so a schedule or a board can be scoped to it.
/// </remarks>
public class TickerGroup
{
    /// <summary>Group identity.</summary>
    public Guid GroupId { get; set; }

    /// <summary>Name the analyst gave it; unique, case-insensitively.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>What the group is for, in the analyst's words.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Where the group is in its lifecycle.</summary>
    public TickerGroupState State { get; set; } = TickerGroupState.Active;

    /// <summary>Principal that created the group.</summary>
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>Instant the group was created (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Principal that last changed the state.</summary>
    public string? StateChangedBy { get; set; }

    /// <summary>Instant the state last changed (UTC).</summary>
    public DateTimeOffset? StateChangedAt { get; set; }

    /// <summary>The state the group held before it was retired, so a restore returns it to where it was.</summary>
    public TickerGroupState? PreviousState { get; set; }

    /// <summary>Why the group was retired, in the words of the principal that retired it.</summary>
    public string? RetiredReason { get; set; }

    /// <summary>The tickers the group holds.</summary>
    public ICollection<TickerGroupMember> Members { get; set; } = new List<TickerGroupMember>();
}

/// <summary>
/// One membership of a tracked ticker in a group (<c>WAVE-4.15</c>): unique per group and opportunity, so a ticker may
/// belong to many groups and a group may hold many tickers, but never the same one twice.
/// </summary>
public class TickerGroupMember
{
    /// <summary>Membership identity.</summary>
    public Guid TickerGroupMemberId { get; set; }

    /// <summary>The group the ticker belongs to.</summary>
    public Guid GroupId { get; set; }

    /// <summary>The opportunity (tracked ticker) in the group.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Principal that added the ticker.</summary>
    public string AddedBy { get; set; } = string.Empty;

    /// <summary>Instant the ticker was added (UTC).</summary>
    public DateTimeOffset AddedAt { get; set; }
}
