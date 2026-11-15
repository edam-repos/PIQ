using PIQ.Domain.Models;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Read filter for canonical opportunities: the multi-domain queries WI-0019 requires — by ticker, sector and
/// industry — as one composable value instead of five overloads.
/// </summary>
/// <param name="Symbol">Exact ticker symbol (case-insensitive), when filtering by symbol.</param>
/// <param name="Sector">Exact sector classification, when filtering by sector.</param>
/// <param name="Industry">Exact industry classification, when filtering by industry.</param>
/// <param name="Skip">Rows to skip, for paging.</param>
/// <param name="Take">Maximum rows to return.</param>
public sealed record OpportunityQueryFilter(
    string? Symbol = null,
    string? Sector = null,
    string? Industry = null,
    int Skip = 0,
    int Take = 100)
{
    /// <summary>Largest page the platform serves in one request.</summary>
    public const int MaxTake = 500;

    /// <summary>Whether any identity filter is set.</summary>
    public bool HasClassificationFilter =>
        !string.IsNullOrWhiteSpace(Symbol) || !string.IsNullOrWhiteSpace(Sector) || !string.IsNullOrWhiteSpace(Industry);

    /// <summary>Clamps paging into the accepted range so a caller cannot ask for a million rows.</summary>
    /// <returns>This filter with <see cref="Skip"/> and <see cref="Take"/> inside their bounds.</returns>
    public OpportunityQueryFilter Normalized() =>
        this with
        {
            Skip = Math.Max(0, Skip),
            Take = Take <= 0 ? 100 : Math.Min(Take, MaxTake),
        };
}
