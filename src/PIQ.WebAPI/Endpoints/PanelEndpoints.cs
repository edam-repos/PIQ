using PIQ.Application.Panels;
using PIQ.Domain.Models;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The panel registry's surface (<c>WAVE-4.17</c>, <c>WI-0275</c>): a panel's state is an administrable fact, so the read is
/// open to every signed-in reader and the change needs <c>Administration.Manage</c> (<c>D15</c>: the administrator and the
/// developer are the same principal).
/// </summary>
public static class PanelEndpoints
{
    /// <summary>Maps <c>/api/panels</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqPanelEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var panels = app.MapGroup("/api/panels").WithTags("Panels");

        panels.MapGet("/", async (IPanelRegistryService registry, CancellationToken cancellationToken) =>
            {
                var listed = await registry.ListAsync(cancellationToken).ConfigureAwait(false);
                return Results.Ok(listed);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListPanels")
            .WithSummary(
                "Lists every panel that has a recorded state. A panel with no row is a draft by convention, so this read is " +
                "the record of what has been promoted, retired or deliberately left in draft. Requires Opportunity.Read.");

        panels.MapPost("/{panelKey}/state", async (
                string panelKey,
                PanelStateWrite request,
                HttpContext http,
                IPanelRegistryService registry,
                CancellationToken cancellationToken) =>
            {
                if (!Enum.TryParse<PanelState>(request.State, ignoreCase: true, out var state))
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]>(StringComparer.Ordinal)
                        {
                            ["state"] = [$"'{request.State}' is not a panel state. Draft, Visible or Retired."],
                        });
                }

                var result = await registry
                    .SetStateAsync(panelKey, state, request.Title, request.Area, request.Reason, Actor(http), cancellationToken)
                    .ConfigureAwait(false);

                return result.Panel is null
                    ? Results.Problem(title: "The panel was refused", detail: result.Problem, statusCode: result.StatusCode)
                    : Results.Json(result.Panel, statusCode: result.StatusCode);
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("SetPanelState")
            .WithSummary(
                "Promotes, demotes or retires a panel. Promoting and retiring need a reason, and the principal, the instant " +
                "and the reason are recorded; a panel with no row is created as a draft first. Requires " +
                "Administration.Manage.");

        return app;
    }

    private static string Actor(HttpContext http) => http.User.ToSecurityPrincipal().Name;
}

/// <summary>The body of a panel state change.</summary>
/// <param name="State"><c>Draft</c>, <c>Visible</c> or <c>Retired</c>.</param>
/// <param name="Title">The panel's title, so the registry reads on its own.</param>
/// <param name="Area">The area the panel belongs to.</param>
/// <param name="Reason">Why; required for a promotion and a retirement.</param>
public sealed record PanelStateWrite(string? State, string? Title, string? Area, string? Reason);
