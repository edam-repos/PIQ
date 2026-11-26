namespace PIQ.Client.Shared;

/// <summary>One recorded opportunity as Workbench 2's screening grid shows it (<c>WI-0044</c>).</summary>
/// <remarks>
/// Every member is a column the platform recorded on <c>GET /api/opportunities</c>. The seven MOIF sub-scores are not here
/// on purpose: they are a live read per opportunity (<c>…/metrics/dimensions</c>), so a grid that showed them would issue
/// one request per row and a grid that derived them would be the analytic number <c>DEC-035</c> forbids
/// (<c>DEC-093</c>).
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Recorded ticker.</param>
/// <param name="CompanyName">Recorded company name.</param>
/// <param name="Sector">Recorded sector.</param>
/// <param name="Industry">Recorded industry.</param>
/// <param name="Lifecycle">Recorded lifecycle state, as a name.</param>
/// <param name="ThesisHealth">Recorded thesis health (0–100).</param>
/// <param name="Confidence">Recorded confidence (0–100).</param>
/// <param name="Predictability">Recorded predictability (0–100).</param>
/// <param name="AssumptionCount">Recorded assumption count.</param>
/// <param name="RiskCount">Recorded risk count.</param>
/// <param name="CatalystCount">Recorded catalyst count.</param>
/// <param name="RequiresHumanReview">Whether the last recorded assessment demands a human decision.</param>
/// <param name="LastHealthAssessmentAt">When the platform last assessed the thesis, absent when it never did.</param>
public sealed record PiqScreeningRow(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    string Sector,
    string Industry,
    string Lifecycle,
    decimal ThesisHealth,
    decimal Confidence,
    decimal Predictability,
    int AssumptionCount,
    int RiskCount,
    int CatalystCount,
    bool RequiresHumanReview,
    DateTime? LastHealthAssessmentAt);

/// <summary>The orderings the screening grid offers, each over a recorded column (<c>DEC-093</c>).</summary>
public enum PiqScreeningSort
{
    /// <summary>The order the route returned, untouched.</summary>
    RecordedOrder = 0,

    /// <summary>Recorded ticker, ordinal-ascending.</summary>
    Symbol = 1,

    /// <summary>Recorded thesis health, ascending.</summary>
    ThesisHealth = 2,

    /// <summary>Recorded confidence, ascending.</summary>
    Confidence = 3,

    /// <summary>Recorded predictability, ascending.</summary>
    Predictability = 4,

    /// <summary>Recorded assumption count, ascending.</summary>
    AssumptionCount = 5,
}

/// <summary>
/// Workbench 2's screening grid (<c>WI-0044</c>, <c>DEC-089</c>, <c>DEC-093</c>): one recorded page of opportunities, the
/// text filter over its recorded text columns, and the sortings over its recorded values.
/// </summary>
/// <remarks>
/// Filtering and sorting a page of recorded values is presentation, not analysis: no score is computed, no composite is
/// ranked and no row is added or dropped except by the filter the analyst typed. The order is total and deterministic — the
/// chosen column, then the recorded symbol, then the identifier — so two renders of the same page print the same order and
/// two rows with equal scores never swap places between reads.
/// </remarks>
public static class PiqScreeningGrid
{
    /// <summary>Rows one page of the grid asks the platform for by default.</summary>
    public const int DefaultPageSize = 50;

    /// <summary>The recorded text columns the filter reads.</summary>
    public static IReadOnlyList<string> FilteredColumns { get; } = ["Symbol", "Company", "Sector", "Industry"];

    /// <summary>Projects a recorded page into one row per opportunity, in the route's order.</summary>
    /// <param name="page">The recorded page, or <c>null</c> when the read failed.</param>
    /// <returns>The rows; empty when the page is empty or absent.</returns>
    public static IReadOnlyList<PiqScreeningRow> From(OpportunityPage? page)
    {
        if (page is null || page.Items.Count == 0)
        {
            return [];
        }

        var rows = new List<PiqScreeningRow>(page.Items.Count);

        foreach (var item in page.Items)
        {
            rows.Add(new PiqScreeningRow(
                item.OpportunityId,
                item.Symbol,
                item.CompanyName,
                item.Sector,
                item.Industry,
                item.Thesis.LifecycleState.ToString(),
                item.Thesis.ThesisHealthScore,
                item.Thesis.ConfidenceScore,
                item.Thesis.PredictabilityScore,
                item.Thesis.AssumptionCount,
                item.Thesis.RiskCount,
                item.Thesis.CatalystCount,
                item.Thesis.RequiresHumanReview,
                item.Thesis.LastHealthAssessmentAt));
        }

        return rows;
    }

    /// <summary>
    /// Filters rows on the recorded text columns. Every whitespace-separated token must appear in at least one of
    /// <see cref="FilteredColumns"/>; a blank query matches everything.
    /// </summary>
    /// <param name="rows">Rows to filter.</param>
    /// <param name="query">What the analyst typed.</param>
    /// <returns>The matching rows, in the order they arrived.</returns>
    public static IReadOnlyList<PiqScreeningRow> Filter(IReadOnlyList<PiqScreeningRow> rows, string? query)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (string.IsNullOrWhiteSpace(query))
        {
            return rows;
        }

        var tokens = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens.Length == 0)
        {
            return rows;
        }

        return rows
            .Where(row => tokens.All(token => Matches(row, token)))
            .ToArray();
    }

    /// <summary>Orders rows by one recorded column, with a deterministic tie-break.</summary>
    /// <param name="rows">Rows to order.</param>
    /// <param name="sort">Which recorded column to order by.</param>
    /// <returns>The ordered rows; the same rows, never a subset.</returns>
    public static IReadOnlyList<PiqScreeningRow> Sort(IReadOnlyList<PiqScreeningRow> rows, PiqScreeningSort sort)
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (sort == PiqScreeningSort.RecordedOrder || rows.Count < 2)
        {
            return rows;
        }

        var ordered = sort switch
        {
            PiqScreeningSort.Symbol => rows.OrderBy(row => row.Symbol, StringComparer.Ordinal),
            PiqScreeningSort.ThesisHealth => rows.OrderBy(row => row.ThesisHealth),
            PiqScreeningSort.Confidence => rows.OrderBy(row => row.Confidence),
            PiqScreeningSort.Predictability => rows.OrderBy(row => row.Predictability),
            PiqScreeningSort.AssumptionCount => rows.OrderBy(row => row.AssumptionCount),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Unknown screening sort."),
        };

        // The tie-break is recorded data too, and it is total: a symbol can repeat in a page, an identifier cannot.
        return ordered
            .ThenBy(row => row.Symbol, StringComparer.Ordinal)
            .ThenBy(row => row.OpportunityId)
            .ToArray();
    }

    private static bool Matches(PiqScreeningRow row, string token) =>
        row.Symbol.Contains(token, StringComparison.OrdinalIgnoreCase)
        || row.CompanyName.Contains(token, StringComparison.OrdinalIgnoreCase)
        || row.Sector.Contains(token, StringComparison.OrdinalIgnoreCase)
        || row.Industry.Contains(token, StringComparison.OrdinalIgnoreCase);
}
