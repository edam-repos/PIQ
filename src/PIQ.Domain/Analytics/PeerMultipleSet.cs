namespace PIQ.Domain.Analytics;

/// <summary>
/// The measures a peer is compared on (<c>WAVE-4.4</c>, <c>DEC-183</c>): a price multiple, a price-to-sales, a
/// price-to-funds-from-operations and an enterprise-value multiple. They are named once here because a measure is the key a
/// median is stored and looked up under — two spellings of <c>EV/EBITDA</c> would be two medians.
/// </summary>
public static class PeerMeasures
{
    /// <summary>Price ÷ trailing-twelve-month earnings per share.</summary>
    public const string PriceToEarnings = "P/E";

    /// <summary>Market value ÷ trailing-twelve-month revenue.</summary>
    public const string PriceToSales = "P/S";

    /// <summary>Price ÷ funds from operations — the real-estate convention.</summary>
    public const string PriceToFundsFromOperations = "P/FFO";

    /// <summary>Enterprise value ÷ earnings before interest, tax, depreciation and amortisation.</summary>
    public const string EnterpriseValueToEbitda = "EV/EBITDA";

    /// <summary>The measures the tracked cohort derives, in reading order.</summary>
    public static IReadOnlyList<string> Tracked { get; } =
    [
        PriceToEarnings,
        PriceToSales,
        EnterpriseValueToEbitda,
    ];
}

/// <summary>
/// The cohort a multiple is applied over (<c>WAVE-4.4</c>, <c>WI-0246</c>, <c>DEC-183</c>): one median per measure and the
/// basis that produced them — the analyst's authored peers or the tracked sector.
/// </summary>
/// <remarks>
/// A cohort is a <b>read</b>, not an authored parameter, so it travels as an argument rather than inside
/// <see cref="ValuationMethodInputs"/> (<c>DEC-181</c>). Handing the calculator the medians — rather than the peers — is what
/// stops it deriving a median of its own and disagreeing with the cohort read the reader is looking at.
/// </remarks>
/// <param name="Basis">How the cohort was selected, in the cohort read's own words.</param>
/// <param name="Medians">One median per measure, each with its count, range and reason.</param>
public sealed record PeerMultipleSet(string Basis, IReadOnlyList<PeerMultipleMedian> Medians)
{
    /// <summary>An empty set, with the reason the cohort is not there.</summary>
    /// <param name="basis">The basis, stated as an absence.</param>
    /// <returns>A set with no medians.</returns>
    public static PeerMultipleSet Empty(string basis) => new(basis, []);

    /// <summary>The median for one measure, or <c>null</c> when the cohort does not carry it.</summary>
    /// <param name="measure">The measure to look up, from <see cref="PeerMeasures"/>.</param>
    /// <returns>The median, or <c>null</c>.</returns>
    public PeerMultipleMedian? Median(string measure) =>
        Medians.FirstOrDefault(candidate =>
            string.Equals(candidate.Measure, measure, StringComparison.OrdinalIgnoreCase));

    /// <summary>The measures the set actually carries, for the answer's basis line.</summary>
    public IReadOnlyList<string> Measures => Medians.Select(median => median.Measure).ToArray();
}
