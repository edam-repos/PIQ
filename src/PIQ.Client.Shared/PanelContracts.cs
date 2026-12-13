namespace PIQ.Client.Shared;

/// <summary>
/// One main panel's recorded state (<c>WAVE-4.17</c>, <c>WI-0284</c>): its stable key and where it is in its lifecycle.
/// </summary>
/// <param name="PanelKey">The stable key, such as <c>opportunities.fill-schedule</c>.</param>
/// <param name="Title">The title the panel shows.</param>
/// <param name="Area">The area it belongs to.</param>
/// <param name="State"><c>Draft</c>, <c>Visible</c> or <c>Retired</c>.</param>
/// <param name="ChangedBy">Principal that last changed it.</param>
/// <param name="ChangedAt">Instant of the last change.</param>
/// <param name="Reason">Why it was changed.</param>
public sealed record PanelRegistration(
    string PanelKey,
    string Title,
    string Area,
    string State,
    string ChangedBy,
    DateTimeOffset ChangedAt,
    string? Reason);
