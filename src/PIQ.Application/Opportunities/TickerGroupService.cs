using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Opportunities;

/// <summary>
/// One ticker a group holds, as the read serves it (<c>WAVE-4.16-Refinement</c>, <c>WI-0285</c>): the identifier the
/// membership routes take, the <b>symbol</b> and the <b>company name</b>, so the editor can show a group's members without
/// loading the whole store and a reader can recognise "Microsoft" beside "MSFT".
/// </summary>
/// <param name="OpportunityId">Canonical identifier of the tracked ticker.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="CompanyName">The company's expanded name, as the security identity records it.</param>
public sealed record TickerGroupMemberView(Guid OpportunityId, string Symbol, string CompanyName);

/// <summary>One ticker group as the API serves it (<c>WAVE-4.15</c>).</summary>
/// <param name="GroupId">Group identity.</param>
/// <param name="Name">The name the analyst gave it.</param>
/// <param name="Description">What it is for.</param>
/// <param name="State"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
/// <param name="CreatedBy">Principal that created it.</param>
/// <param name="CreatedAt">Instant it was created.</param>
/// <param name="Members">The tickers it holds, with their symbols and names.</param>
/// <param name="RetiredReason">Why it was retired, when it was.</param>
public sealed record TickerGroupView(
    Guid GroupId,
    string Name,
    string Description,
    string State,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<TickerGroupMemberView> Members,
    string? RetiredReason)
{
    /// <summary>The members' identifiers, kept as a projection so a reader that only wants ids is unchanged.</summary>
    public IReadOnlyList<Guid> MemberOpportunityIds => Members.Select(member => member.OpportunityId).ToArray();

    /// <summary>How many tickers the group holds.</summary>
    public int MemberCount => Members.Count;
}

/// <summary>The answer to one group operation: a group, or the status and reason a caller is refused with.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Group">The group after the operation, when it succeeded.</param>
/// <param name="Problem">Why it was refused, when it was.</param>
public sealed record TickerGroupResult(int StatusCode, TickerGroupView? Group, string? Problem);

/// <summary>
/// The analyst's ticker groups (<c>WAVE-4.15</c>, <c>WI-0271</c>): a named set of tracked tickers, many-to-many, with a
/// lifecycle — <c>Active</c>, <c>Inactive</c>, <c>Retired</c> — and a membership that is unique per group and ticker.
/// </summary>
public interface ITickerGroupService
{
    /// <summary>Lists the groups, with their members.</summary>
    /// <param name="includeRetired">Whether retired groups are listed; they are not, by default.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The groups, by name.</returns>
    Task<IReadOnlyList<TickerGroupView>> ListAsync(bool includeRetired = false, CancellationToken cancellationToken = default);

    /// <summary>Reads one group.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>404</c>.</returns>
    Task<TickerGroupResult> GetAsync(Guid groupId, CancellationToken cancellationToken = default);

    /// <summary>Creates a group.</summary>
    /// <param name="name">Name; unique case-insensitively, 1–64 characters after trimming.</param>
    /// <param name="description">What it is for.</param>
    /// <param name="actor">Principal creating it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>400</c>/<c>409</c>.</returns>
    Task<TickerGroupResult> CreateAsync(string name, string? description, string actor, CancellationToken cancellationToken = default);

    /// <summary>Renames a group or changes its description.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="name">New name.</param>
    /// <param name="description">New description.</param>
    /// <param name="actor">Principal changing it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>400</c>/<c>404</c>/<c>409</c>.</returns>
    Task<TickerGroupResult> UpdateAsync(Guid groupId, string name, string? description, string actor, CancellationToken cancellationToken = default);

    /// <summary>Adds a tracked ticker to a group. Adding the same ticker twice is one membership, not two.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityId">Opportunity to add.</param>
    /// <param name="actor">Principal adding it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>404</c>/<c>409</c>.</returns>
    Task<TickerGroupResult> AddMemberAsync(Guid groupId, Guid opportunityId, string actor, CancellationToken cancellationToken = default);

    /// <summary>Removes a ticker from a group.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityId">Opportunity to remove.</param>
    /// <param name="actor">Principal removing it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>404</c>/<c>409</c>.</returns>
    Task<TickerGroupResult> RemoveMemberAsync(Guid groupId, Guid opportunityId, string actor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets a group's membership to exactly this list (<c>WAVE-4.18</c>, <c>WI-0286</c>, <c>DEC-182</c>): the missing tickers
    /// are added, the extra ones removed, in one transaction. This is what the editor's <b>Save membership</b> calls, so a
    /// staged selection is one write rather than one call per ticker.
    /// </summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="opportunityIds">The tickers the group should hold; an empty list empties it.</param>
    /// <param name="actor">Principal making the change; recorded on every membership added.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group after the change, or a <c>400</c>/<c>404</c>/<c>409</c>.</returns>
    Task<TickerGroupResult> SetMembersAsync(
        Guid groupId,
        IReadOnlyList<Guid> opportunityIds,
        string actor,
        CancellationToken cancellationToken = default);

    /// <summary>Moves a group through its lifecycle: activate, deactivate, retire (with a reason) or restore.</summary>
    /// <param name="groupId">Group identity.</param>
    /// <param name="state">State to move to.</param>
    /// <param name="reason">Why, required when retiring.</param>
    /// <param name="actor">Principal moving it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group, or a <c>400</c>/<c>404</c>.</returns>
    Task<TickerGroupResult> SetStateAsync(
        Guid groupId,
        TickerGroupState state,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The ticker groups' write and read path (<c>WAVE-4.15</c>). A group is not a portfolio (<c>DEC-106</c>): it names
/// tracked tickers, and nothing here prices, weights or executes anything.
/// </summary>
public sealed class TickerGroupService : ITickerGroupService
{
    /// <summary>Longest name accepted, matching the column.</summary>
    public const int MaximumNameLength = 64;

    /// <summary>Longest description accepted, matching the column.</summary>
    public const int MaximumDescriptionLength = 256;

    private readonly SqlServerDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record.</param>
    /// <param name="timeProvider">Clock for the audit instants.</param>
    public TickerGroupService(SqlServerDbContext db, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TickerGroupView>> ListAsync(
        bool includeRetired = false,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TickerGroups
            .AsNoTracking()
            .Include(group => group.Members)
            .AsQueryable();

        if (!includeRetired)
        {
            query = query.Where(group => group.State != TickerGroupState.Retired);
        }

        var groups = await query
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var identities = await ResolveAsync(
                groups.SelectMany(group => group.Members).Select(member => member.OpportunityId),
                cancellationToken)
            .ConfigureAwait(false);

        return groups.Select(group => Map(group, identities)).ToArray();
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> GetAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        return group is null
            ? NotFound(groupId)
            : new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> CreateAsync(
        string name,
        string? description,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(name);

        if (normalized.Problem is not null)
        {
            return new TickerGroupResult(400, null, normalized.Problem);
        }

        if (await NameTakenAsync(normalized.Name, null, cancellationToken).ConfigureAwait(false))
        {
            return new TickerGroupResult(
                409,
                null,
                $"A group named '{normalized.Name}' already exists; the name is compared case-insensitively.");
        }

        var group = new TickerGroup
        {
            GroupId = Guid.NewGuid(),
            Name = normalized.Name,
            Description = Truncate(description?.Trim()),
            State = TickerGroupState.Active,
            CreatedBy = actor,
            CreatedAt = _timeProvider.GetUtcNow(),
        };

        _db.TickerGroups.Add(group);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new TickerGroupResult(201, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> UpdateAsync(
        Guid groupId,
        string name,
        string? description,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        if (group is null)
        {
            return NotFound(groupId);
        }

        if (group.State == TickerGroupState.Retired)
        {
            return await RetiredAsync(group, cancellationToken).ConfigureAwait(false);
        }

        var normalized = Normalize(name);

        if (normalized.Problem is not null)
        {
            return new TickerGroupResult(400, null, normalized.Problem);
        }

        if (await NameTakenAsync(normalized.Name, groupId, cancellationToken).ConfigureAwait(false))
        {
            return new TickerGroupResult(409, null, $"A group named '{normalized.Name}' already exists.");
        }

        group.Name = normalized.Name;
        group.Description = Truncate(description?.Trim());
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> AddMemberAsync(
        Guid groupId,
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        if (group is null)
        {
            return NotFound(groupId);
        }

        if (group.State == TickerGroupState.Retired)
        {
            return await RetiredAsync(group, cancellationToken).ConfigureAwait(false);
        }

        var identity = await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.OpportunityId == opportunityId)
            .Select(opportunity => opportunity.Identity)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        if (identity is null)
        {
            return new TickerGroupResult(404, null, $"No opportunity is recorded with identifier '{opportunityId}'.");
        }

        // A member must be a security a reader could see (WAVE-4.13): a group is a set of tickers, not a set of rows.
        if (!OpportunityVisibility.IsVisible(identity))
        {
            return new TickerGroupResult(
                404,
                null,
                $"'{identity.Symbol}' cannot join a group: {OpportunityVisibility.Ineligibility(identity)}.");
        }

        if (group.Members.Any(member => member.OpportunityId == opportunityId))
        {
            return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
        }

        group.Members.Add(new TickerGroupMember
        {
            TickerGroupMemberId = Guid.NewGuid(),
            GroupId = group.GroupId,
            OpportunityId = opportunityId,
            AddedBy = actor,
            AddedAt = _timeProvider.GetUtcNow(),
        });

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> RemoveMemberAsync(
        Guid groupId,
        Guid opportunityId,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        if (group is null)
        {
            return NotFound(groupId);
        }

        if (group.State == TickerGroupState.Retired)
        {
            return await RetiredAsync(group, cancellationToken).ConfigureAwait(false);
        }

        var member = group.Members.FirstOrDefault(candidate => candidate.OpportunityId == opportunityId);

        if (member is null)
        {
            // Removing what is not there is the state the caller asked for: one answer, whoever repeats it.
            return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
        }

        group.Members.Remove(member);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> SetMembersAsync(
        Guid groupId,
        IReadOnlyList<Guid> opportunityIds,
        string actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        if (group is null)
        {
            return NotFound(groupId);
        }

        if (group.State == TickerGroupState.Retired)
        {
            return await RetiredAsync(group, cancellationToken).ConfigureAwait(false);
        }

        var requested = opportunityIds.Distinct().ToArray();

        if (requested.Length > 0)
        {
            var resolved = await _db.Opportunities
                .AsNoTracking()
                .Where(opportunity => requested.Contains(opportunity.OpportunityId))
                .Select(opportunity => new { opportunity.OpportunityId, opportunity.Identity })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var missing = requested.Except(resolved.Select(row => row.OpportunityId)).FirstOrDefault();

            if (missing != default)
            {
                return new(404, null, $"No opportunity is recorded with identifier '{missing}'.");
            }

            foreach (var row in resolved)
            {
                // A member must be a security a reader could see (WAVE-4.13): a group is a set of tickers, not of rows.
                if (!OpportunityVisibility.IsVisible(row.Identity))
                {
                    return new(
                        404,
                        null,
                        $"'{row.Identity.Symbol}' cannot join a group: {OpportunityVisibility.Ineligibility(row.Identity)}.");
                }
            }
        }

        var held = group.Members.Select(member => member.OpportunityId).ToHashSet();
        var now = _timeProvider.GetUtcNow();

        foreach (var member in group.Members.Where(member => !requested.Contains(member.OpportunityId)).ToArray())
        {
            group.Members.Remove(member);
        }

        foreach (var opportunityId in requested.Where(id => !held.Contains(id)))
        {
            group.Members.Add(new TickerGroupMember
            {
                TickerGroupMemberId = Guid.NewGuid(),
                GroupId = groupId,
                OpportunityId = opportunityId,
                AddedBy = actor,
                AddedAt = now,
            });
        }

        // One transaction for the whole reconciliation: the group is never half-membership (DEC-182 point 3).
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    /// <inheritdoc />
    public async Task<TickerGroupResult> SetStateAsync(
        Guid groupId,
        TickerGroupState state,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var group = await FindAsync(groupId, cancellationToken).ConfigureAwait(false);

        if (group is null)
        {
            return NotFound(groupId);
        }

        var now = _timeProvider.GetUtcNow();

        if (state == TickerGroupState.Retired)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return new TickerGroupResult(
                    400,
                    null,
                    "Retiring a group needs a reason: it is the record of why it is no longer needed.");
            }

            if (group.State == TickerGroupState.Retired)
            {
                return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
            }

            group.PreviousState = group.State;
            group.RetiredReason = reason.Trim();
        }
        else if (group.State == TickerGroupState.Retired)
        {
            // Restoring returns the group to the state it held before it was retired (D14).
            state = group.PreviousState ?? TickerGroupState.Active;
            group.PreviousState = null;
            group.RetiredReason = null;
        }

        group.State = state;
        group.StateChangedBy = actor;
        group.StateChangedAt = now;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new TickerGroupResult(200, await MapAsync(group, cancellationToken).ConfigureAwait(false), null);
    }

    private async Task<TickerGroup?> FindAsync(Guid groupId, CancellationToken cancellationToken) =>
        await _db.TickerGroups
            .Include(group => group.Members)
            .FirstOrDefaultAsync(group => group.GroupId == groupId, cancellationToken)
            .ConfigureAwait(false);

    private async Task<bool> NameTakenAsync(string name, Guid? exceptGroupId, CancellationToken cancellationToken)
    {
        var lowered = name.ToLowerInvariant();

        return await _db.TickerGroups
            .AsNoTracking()
            .AnyAsync(
                group => group.Name.ToLower() == lowered && (exceptGroupId == null || group.GroupId != exceptGroupId),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static (string Name, string? Problem) Normalize(string? name)
    {
        var trimmed = (name ?? string.Empty).Trim();

        if (trimmed.Length == 0)
        {
            return (string.Empty, "A group needs a name.");
        }

        return trimmed.Length > MaximumNameLength
            ? (trimmed, $"A group name may be at most {MaximumNameLength} characters.")
            : (trimmed, null);
    }

    private static string Truncate(string? description) =>
        description is null
            ? string.Empty
            : description.Length <= MaximumDescriptionLength ? description : description[..MaximumDescriptionLength];

    private static TickerGroupResult NotFound(Guid groupId) =>
        new(404, null, $"No ticker group is recorded with identifier '{groupId}'.");

    private async Task<TickerGroupResult> RetiredAsync(TickerGroup group, CancellationToken cancellationToken) =>
        new(
            409,
            await MapAsync(group, cancellationToken).ConfigureAwait(false),
            "The group is retired: it is read-only until it is restored.");

    /// <summary>
    /// Maps a group with its members resolved to their symbols and names (<c>WAVE-4.16-Refinement</c>, <c>WI-0285</c>).
    /// </summary>
    private async Task<TickerGroupView> MapAsync(TickerGroup group, CancellationToken cancellationToken)
    {
        var identities = await ResolveAsync(
                group.Members.Select(member => member.OpportunityId),
                cancellationToken)
            .ConfigureAwait(false);

        return Map(group, identities);
    }

    /// <summary>
    /// Reads the symbol and company name of every named ticker in one query, so a group's members never cost a read each.
    /// </summary>
    /// <remarks>
    /// A membership row whose opportunity no longer exists is still listed, with the identifier as its label: the group
    /// records the membership, and dropping it silently would hide a row the reader may want to remove.
    /// </remarks>
    private async Task<Dictionary<Guid, TickerGroupMemberView>> ResolveAsync(
        IEnumerable<Guid> opportunityIds,
        CancellationToken cancellationToken)
    {
        var distinct = opportunityIds.Distinct().ToArray();
        var resolved = new Dictionary<Guid, TickerGroupMemberView>(distinct.Length);

        if (distinct.Length == 0)
        {
            return resolved;
        }

        var rows = await _db.Opportunities
            .AsNoTracking()
            .Where(opportunity => distinct.Contains(opportunity.OpportunityId))
            .Select(opportunity => new
            {
                opportunity.OpportunityId,
                opportunity.Identity.Symbol,
                opportunity.Identity.CompanyName,
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var row in rows)
        {
            resolved[row.OpportunityId] = new TickerGroupMemberView(row.OpportunityId, row.Symbol, row.CompanyName);
        }

        return resolved;
    }

    private static TickerGroupView Map(TickerGroup group, IReadOnlyDictionary<Guid, TickerGroupMemberView> identities) =>
        new(
            group.GroupId,
            group.Name,
            group.Description,
            group.State.ToString(),
            group.CreatedBy,
            group.CreatedAt,
            group.Members
                .Select(member => identities.TryGetValue(member.OpportunityId, out var identity)
                    ? identity
                    : new TickerGroupMemberView(member.OpportunityId, member.OpportunityId.ToString("N")[..8].ToUpperInvariant(), "No recorded identity"))
                .OrderBy(member => member.Symbol, StringComparer.Ordinal)
                .ToArray(),
            group.RetiredReason);
}




