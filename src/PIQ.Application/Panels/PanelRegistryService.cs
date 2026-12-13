using Microsoft.EntityFrameworkCore;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Panels;

/// <summary>One main panel as the API serves it (<c>WAVE-4.17</c>): its stable key, its title, its area and its state.</summary>
/// <param name="PanelKey">The stable key, such as <c>dashboard.moif-radar</c>.</param>
/// <param name="Title">The title the panel shows.</param>
/// <param name="Area">The area the panel belongs to.</param>
/// <param name="State"><c>Draft</c>, <c>Visible</c> or <c>Retired</c>.</param>
/// <param name="ChangedBy">Principal that last changed the state.</param>
/// <param name="ChangedAt">Instant of the last change.</param>
/// <param name="Reason">Why the last change was made.</param>
public sealed record PanelView(
    string PanelKey,
    string Title,
    string Area,
    string State,
    string ChangedBy,
    DateTimeOffset ChangedAt,
    string? Reason);

/// <summary>The answer to one panel operation.</summary>
/// <param name="StatusCode">The status the route answers with.</param>
/// <param name="Panel">The panel after the operation, when it succeeded.</param>
/// <param name="Problem">Why it was refused, when it was.</param>
public sealed record PanelResult(int StatusCode, PanelView? Panel, string? Problem);

/// <summary>
/// The panel registry (<c>WAVE-4.17</c>, <c>WI-0274</c>): a main panel carries a stable key and a recorded state, so it can
/// be written in the open, promoted when it is usable, and retired without a deployment and without a per-user matrix.
/// </summary>
public interface IPanelRegistryService
{
    /// <summary>Lists the panels that have a recorded state.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The panels, by key.</returns>
    Task<IReadOnlyList<PanelView>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Moves a panel through its lifecycle, recording the principal, the instant and the reason.</summary>
    /// <param name="panelKey">The panel's stable key.</param>
    /// <param name="state">State to move to.</param>
    /// <param name="title">The panel's title, recorded so the registry reads on its own.</param>
    /// <param name="area">The area the panel belongs to.</param>
    /// <param name="reason">Why; required for a promotion and a retirement.</param>
    /// <param name="actor">Principal moving it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The panel, or a <c>400</c>.</returns>
    Task<PanelResult> SetStateAsync(
        string panelKey,
        PanelState state,
        string? title,
        string? area,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The registry's write path (<c>WAVE-4.17</c>). A panel's state lives in the system of record, not in markup, so promoting
/// one is an act with an author, an instant and a reason — and demoting it records the same.
/// </summary>
public sealed class PanelRegistryService : IPanelRegistryService
{
    private readonly SqlServerDbContext _db;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record.</param>
    /// <param name="timeProvider">Clock for the audit.</param>
    public PanelRegistryService(SqlServerDbContext db, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PanelView>> ListAsync(CancellationToken cancellationToken = default)
    {
        var panels = await _db.PanelRegistrations
            .AsNoTracking()
            .OrderBy(panel => panel.PanelKey)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return panels.Select(Map).ToArray();
    }

    /// <inheritdoc />
    public async Task<PanelResult> SetStateAsync(
        string panelKey,
        PanelState state,
        string? title,
        string? area,
        string? reason,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var key = (panelKey ?? string.Empty).Trim();

        if (key.Length == 0)
        {
            return new PanelResult(400, null, "A panel is addressed by its key, and the key was empty.");
        }

        // Promotion and retirement are acts of judgement, so both carry the reason they were made; a draft does not need
        // one, because going back to draft is how a panel is taken out of sight while it is being reworked.
        if (state != PanelState.Draft && string.IsNullOrWhiteSpace(reason))
        {
            return new PanelResult(
                400,
                null,
                state == PanelState.Visible
                    ? "Promoting a panel needs a reason: it is the record of why it became visible."
                    : "Retiring a panel needs a reason: it is the record of why it is no longer offered.");
        }

        var panel = await _db.PanelRegistrations
            .FirstOrDefaultAsync(candidate => candidate.PanelKey == key, cancellationToken)
            .ConfigureAwait(false);

        if (panel is null)
        {
            panel = new PanelRegistration
            {
                PanelKey = key,
                Title = string.IsNullOrWhiteSpace(title) ? key : title.Trim(),
                Area = string.IsNullOrWhiteSpace(area) ? key.Split('.')[0] : area.Trim(),
                State = PanelState.Draft,
            };

            _db.PanelRegistrations.Add(panel);
        }
        else if (!string.IsNullOrWhiteSpace(title))
        {
            panel.Title = title.Trim();
        }

        panel.PreviousState = panel.State;
        panel.State = state;
        panel.ChangedBy = actor;
        panel.ChangedAt = _timeProvider.GetUtcNow();
        panel.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new PanelResult(200, Map(panel), null);
    }

    private static PanelView Map(PanelRegistration panel) =>
        new(panel.PanelKey, panel.Title, panel.Area, panel.State.ToString(), panel.ChangedBy, panel.ChangedAt, panel.Reason);
}
