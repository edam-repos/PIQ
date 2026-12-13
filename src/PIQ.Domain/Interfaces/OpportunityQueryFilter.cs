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
/// <param name="IncludeHidden">
/// Whether rows that are not usable securities — the platform fixture, a symbol that is not a ticker, an identity that
/// never resolved — are included (<c>WI-0265</c>). Defaults to <c>false</c>; only the gates pass <c>true</c>.
/// </param>
/// <param name="IncludeArchived">
/// Whether archived opportunities are included (<c>WAVE-3.21</c>, <c>DEC-146</c>). Defaults to <c>false</c>: an archived
/// ticker has left the list. The repository applies it in one place, so a page and its total count cannot disagree.
/// </param>
/// <param name="GroupId">
/// Restricts the page to the tickers one group holds (<c>WAVE-4.16</c>, <c>WI-0272</c>). A group is a set of tracked
/// tickers, so this narrows the list; the page and its total still come from the same filter.
/// </param>
/// <param name="Search">
/// Free text matched against the ticker's <b>symbol or company name</b>, case-insensitively (<c>WAVE-4.16-Refinement</c>,
/// <c>WI-0285</c>, <c>DEC-180</c>): what the group editor's picker types, and what makes a store of a hundred tickers
/// browsable. <see cref="Normalized"/> trims it, and an empty term means "no search" rather than "match nothing".
/// </param>
public sealed record OpportunityQueryFilter(
    string? Symbol = null,
    string? Sector = null,
    string? Industry = null,
    int Skip = 0,
    int Take = 100,
    bool IncludeArchived = false,
    bool IncludeHidden = false,
    Guid? GroupId = null,
    string? Search = null)
{
    /// <summary>Largest page the platform serves in one request.</summary>
    public const int MaxTake = 500;

    /// <summary>Whether any identity filter is set.</summary>
    public bool HasClassificationFilter =>
        !string.IsNullOrWhiteSpace(Symbol) || !string.IsNullOrWhiteSpace(Sector) || !string.IsNullOrWhiteSpace(Industry);

    /// <summary>Whether a free-text search is set.</summary>
    public bool HasSearch => !string.IsNullOrWhiteSpace(Search);

    /// <summary>Clamps paging into the accepted range so a caller cannot ask for a million rows.</summary>
    /// <returns>This filter with <see cref="Skip"/> and <see cref="Take"/> inside their bounds.</returns>
    public OpportunityQueryFilter Normalized() =>
        this with
        {
            Skip = Math.Max(0, Skip),
            Take = Take <= 0 ? 100 : Math.Min(Take, MaxTake),
            Search = string.IsNullOrWhiteSpace(Search) ? null : Search.Trim(),
        };
}
