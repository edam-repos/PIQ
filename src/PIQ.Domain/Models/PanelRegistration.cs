namespace PIQ.Domain.Models;

/// <summary>
/// Where a main panel is in its lifecycle (<c>WAVE-4.17</c>, <c>WI-0274</c>): a panel is written in the open as
/// <see cref="Draft"/> — visible to the administrator and the developer, hidden from every other reader — becomes
/// <see cref="Visible"/> when it is promoted, and <see cref="Retired"/> when it is withdrawn but kept for the record.
/// </summary>
public enum PanelState
{
    /// <summary>Under construction: administrators and developers only.</summary>
    Draft = 0,

    /// <summary>Promoted: every reader who may see the area sees it.</summary>
    Visible = 1,

    /// <summary>Withdrawn: offered nowhere, kept for the record.</summary>
    Retired = 2,
}

/// <summary>
/// One main panel's recorded state (<c>WAVE-4.17</c>, <c>WI-0274</c>): its stable key, the title it shows, the area it
/// belongs to, where it is in its lifecycle, and the audit of the last change.
/// </summary>
/// <remarks>
/// The key is the identity — <c>dashboard.moif-radar</c>, <c>opportunities.fill-schedule</c>, <c>valuation.board</c> — and it
/// does not change when the title does, so a rename cannot orphan a state. It is the same attribute the collapse module
/// uses (<c>piq-collapse.js</c>), so one name serves both and the two cannot drift.
/// </remarks>
public class PanelRegistration
{
    /// <summary>The stable key, such as <c>dashboard.moif-radar</c>.</summary>
    public string PanelKey { get; set; } = string.Empty;

    /// <summary>The title the panel shows, for the registry's own reading.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The area the panel belongs to, such as <c>dashboard</c> or <c>opportunities</c>.</summary>
    public string Area { get; set; } = string.Empty;

    /// <summary>Where the panel is in its lifecycle.</summary>
    public PanelState State { get; set; } = PanelState.Draft;

    /// <summary>Principal that last changed the state.</summary>
    public string ChangedBy { get; set; } = string.Empty;

    /// <summary>Instant of the last change (UTC).</summary>
    public DateTimeOffset ChangedAt { get; set; }

    /// <summary>Why the last change was made, in the words of the principal that made it.</summary>
    public string? Reason { get; set; }

    /// <summary>The state the panel held before the last change, so a restore returns it to where it was.</summary>
    public PanelState? PreviousState { get; set; }
}
