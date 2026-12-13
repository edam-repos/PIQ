namespace PIQ.Client.Shared.Panels;

/// <summary>
/// One main panel's registration (<c>WAVE-4.17</c>, <c>WI-0274</c>): its stable key, the title it shows and the area it
/// belongs to. The key is what the registry, the collapse memory and the gate all use, so a rename cannot orphan a state.
/// </summary>
/// <param name="Key">The stable key, such as <c>dashboard.moif-radar</c>.</param>
/// <param name="Title">The title the panel shows.</param>
/// <param name="Area">The area it belongs to, such as <c>dashboard</c>.</param>
public sealed record PiqPanel(string Key, string Title, string Area);

/// <summary>
/// The panels this build actually contains (<c>WAVE-4.17</c>). A panel that is not here cannot be rendered at all: the gate
/// resolves the key against this list first and composes nothing when it is absent, so a page cannot show a panel the build
/// never registered. The state — draft, visible, retired — is the server's, read from <c>/api/panels</c>.
/// </summary>
public static class PiqPanelCatalog
{
    /// <summary>Every main panel the shell knows, registered once and keyed.</summary>
    public static readonly IReadOnlyList<PiqPanel> Registered =
    [
        new("dashboard.moif-radar", "MOIF radar", "dashboard"),
        new("dashboard.expectations", "Expectations", "dashboard"),
        new("opportunities.list", "Tracked tickers", "opportunities"),
        new("opportunities.fill-schedule", "Fill schedule", "opportunities"),
        new("opportunities.groups", "Ticker groups", "opportunities"),
        new("valuation.board", "Valuation board", "valuation"),
    ];

    /// <summary>The registered panel with this key, or <c>null</c> when the build does not contain it.</summary>
    /// <param name="key">The panel's stable key.</param>
    /// <returns>The panel, or <c>null</c>.</returns>
    public static PiqPanel? Find(string? key) =>
        string.IsNullOrWhiteSpace(key)
            ? null
            : Registered.FirstOrDefault(panel => string.Equals(panel.Key, key.Trim(), StringComparison.Ordinal));

    /// <summary>
    /// Whether a panel may be composed for this reader (<c>WI-0275</c>): it must be **registered** in this build, it must
    /// not be retired, and a draft belongs to the administrator and the developer alone.
    /// </summary>
    /// <param name="key">The panel's stable key.</param>
    /// <param name="state">The recorded state — <c>Draft</c>, <c>Visible</c> or <c>Retired</c>.</param>
    /// <param name="isAdministrator">Whether the reader is the administrator or the developer (<c>D15</c>).</param>
    /// <returns><c>true</c> when the panel may be composed.</returns>
    /// <remarks>
    /// The gate fails **closed**: an unknown key, an unparseable state or a retired panel composes nothing. A page that
    /// forgets to ask renders less than it could, never more than it should.
    /// </remarks>
    public static bool IsRenderable(string? key, string? state, bool isAdministrator)
    {
        if (Find(key) is null)
        {
            return false;
        }

        var recorded = (state ?? string.Empty).Trim();

        if (recorded.Equals("Retired", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (recorded.Equals("Visible", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Draft — and anything unrecognised, which is a draft that was never promoted.
        return isAdministrator;
    }
}
