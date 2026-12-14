using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The discounted cash flow's nine-cell sensitivity grid as the platform serves it beside a recorded assessment
/// (<c>WAVE-4.7</c>, <c>WI-0290</c>): the grid for one scenario, the four single-input moves and the sentence that says what was
/// measured.
/// </summary>
/// <remarks>
/// <para>
/// <b>A grid the record does not hold.</b> <c>ValuationAssessment</c> stores each method's value and weight, not the cells that
/// produced it, so this grid is <b>derived on read</b> from the record's aggregates and the same set version the assessment
/// names — never re-authored, never computed in the browser (<c>DEC-035</c>).
/// </para>
/// <para>
/// <b>The base cell is the scenario's own value.</b> A reader can see that the middle cell and the method reading are one number
/// at the same inputs; the note reports the spread the grid actually measured rather than restating the document's claim.
/// </para>
/// </remarks>
/// <param name="Kind">Which scenario's grid this is — the base case, the one the panel draws.</param>
/// <param name="Cells">The nine cells, in discount-then-terminal order.</param>
/// <param name="AssessableCells">How many of them produced a value.</param>
/// <param name="BasePerShareValue">The base cell's per-share value, which is the scenario's own, or <c>null</c>.</param>
/// <param name="MinimumChangePercent">The most negative measured change against the base, or <c>null</c>.</param>
/// <param name="MaximumChangePercent">The most positive measured change against the base, or <c>null</c>.</param>
/// <param name="Note">What the grid measured, in the platform's words.</param>
/// <param name="Basis">The set version and the record facts the grid was derived from.</param>
/// <param name="Absence">Why there is no grid — no recorded value in the scenario, or an unreadable set — or <c>null</c>.</param>
public sealed record ValuationSensitivityModel(
    ValuationScenarioKind Kind,
    IReadOnlyList<DiscountedCashFlowSensitivityCell> Cells,
    int AssessableCells,
    decimal? BasePerShareValue,
    decimal? MinimumChangePercent,
    decimal? MaximumChangePercent,
    string Note,
    string Basis,
    string? Absence)
{
    /// <summary>Whether the grid holds any cell.</summary>
    public bool IsAssessable => Cells.Count > 0;
}
