using PIQ.Application.Opportunities;
using PIQ.Domain.Models;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The ticker-group surface (<c>WAVE-4.15</c>, <c>WI-0271</c>): the analyst's own sets of tracked tickers, with a lifecycle
/// — active, inactive, retired — and a membership that is unique per group and ticker. Reads need
/// <c>Opportunity.Read</c>; every write needs <c>Opportunity.Update</c> (<c>D13</c>), because a group is shared
/// organizational data rather than a browser preference.
/// </summary>
public static class TickerGroupEndpoints
{
    /// <summary>Maps <c>/api/ticker-groups</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqTickerGroupEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groups = app.MapGroup("/api/ticker-groups").WithTags("Ticker Groups");

        groups.MapGet("/", async (
                bool? includeRetired,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var listed = await service.ListAsync(includeRetired ?? false, cancellationToken).ConfigureAwait(false);
                return Results.Ok(listed);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListTickerGroups")
            .WithSummary(
                "Lists the ticker groups with their members. Retired groups are excluded unless includeRetired=true. " +
                "A group is a named set of tracked tickers — no positions, no weights, no capital (DEC-106). Requires " +
                "Opportunity.Read.");

        groups.MapGet("/{groupId:guid}", async (
                Guid groupId,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.GetAsync(groupId, cancellationToken).ConfigureAwait(false);
                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("GetTickerGroup");

        groups.MapPost("/", async (
                TickerGroupWrite request,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .CreateAsync(request.Name ?? string.Empty, request.Description, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("CreateTickerGroup")
            .WithSummary(
                "Creates a group. The name is unique case-insensitively, 1–64 characters; a duplicate answers 409 naming it. " +
                "Requires Opportunity.Update.");

        groups.MapPut("/{groupId:guid}", async (
                Guid groupId,
                TickerGroupWrite request,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .UpdateAsync(groupId, request.Name ?? string.Empty, request.Description, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("UpdateTickerGroup");

        groups.MapPost("/{groupId:guid}/members", async (
                Guid groupId,
                TickerGroupMemberWrite request,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .AddMemberAsync(groupId, request.OpportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("AddTickerGroupMember")
            .WithSummary(
                "Adds a tracked ticker to a group. A ticker may belong to many groups; adding the same one twice is one " +
                "membership. A row that is not a usable security (WAVE-4.13) is refused with 404 and the reason.");

        groups.MapDelete("/{groupId:guid}/members/{opportunityId:guid}", async (
                Guid groupId,
                Guid opportunityId,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .RemoveMemberAsync(groupId, opportunityId, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("RemoveTickerGroupMember");

        groups.MapPut("/{groupId:guid}/members", async (
                Guid groupId,
                TickerGroupMembersWrite request,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service
                    .SetMembersAsync(groupId, request.OpportunityIds ?? [], Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("SetTickerGroupMembers")
            .WithSummary(
                "Sets a group's membership to exactly this list: the missing tickers are added and the extra ones removed " +
                "in one transaction, so a staged selection is one write rather than one call per ticker (WAVE-4.18, " +
                "DEC-182). An empty list empties the group. A ticker that is not a usable security is refused with 404 and " +
                "the reason; a retired group answers 409. Requires Opportunity.Update.");

        groups.MapPost("/{groupId:guid}/state", async (
                Guid groupId,
                TickerGroupStateWrite request,
                HttpContext http,
                ITickerGroupService service,
                CancellationToken cancellationToken) =>
            {
                if (!Enum.TryParse<TickerGroupState>(request.State, ignoreCase: true, out var state))
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>(StringComparer.Ordinal)
                        {
                            ["state"] = [$"'{request.State}' is not a group state. Active, Inactive or Retired."],
                        });
                }

                var result = await service
                    .SetStateAsync(groupId, state, request.Reason, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return Answer(result);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityUpdate)
            .WithName("SetTickerGroupState")
            .WithSummary(
                "Moves a group through its lifecycle. Retiring needs a reason and makes the group read-only; restoring " +
                "returns it to the state it held before it was retired. A write against a retired group answers 409 " +
                "naming the state.");

        return app;
    }

    private static IResult Answer(TickerGroupResult result) => result.Group is null || result.StatusCode >= 400
        ? result.Problem is null
            ? Results.StatusCode(result.StatusCode)
            : Results.Problem(title: "The group was refused", detail: result.Problem, statusCode: result.StatusCode)
        : Results.Json(result.Group, statusCode: result.StatusCode);

    private static string Actor(HttpContext http) => http.User.ToSecurityPrincipal().Name;
}

/// <summary>The body of a create or rename request.</summary>
/// <param name="Name">The group's name.</param>
/// <param name="Description">What it is for.</param>
public sealed record TickerGroupWrite(string? Name, string? Description);

/// <summary>The body of an add-member request.</summary>
/// <param name="OpportunityId">The tracked ticker to add.</param>
public sealed record TickerGroupMemberWrite(Guid OpportunityId);

/// <summary>
/// The body of a membership replace (<c>WAVE-4.18</c>, <c>DEC-182</c>): the tickers the group should hold.
/// </summary>
/// <param name="OpportunityIds">Every ticker the group should hold; an empty list empties it.</param>
public sealed record TickerGroupMembersWrite(IReadOnlyList<Guid>? OpportunityIds);

/// <summary>The body of a state change.</summary>
/// <param name="State"><c>Active</c>, <c>Inactive</c> or <c>Retired</c>.</param>
/// <param name="Reason">Why, required when retiring.</param>
public sealed record TickerGroupStateWrite(string? State, string? Reason);
