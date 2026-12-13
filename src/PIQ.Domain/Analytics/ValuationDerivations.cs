namespace PIQ.Domain.Analytics;

/// <summary>
/// One derived figure a valuation reads — market capitalisation, enterprise value, EBITDA, a per-share conversion
/// (<c>WI-0242</c>) — with the basis that produced it and the reason when it could not be produced.
/// </summary>
/// <param name="Name">The quantity's name, as the payload reports it.</param>
/// <param name="Value">The derived value, or <c>null</c> when the record does not carry its components.</param>
/// <param name="Basis">How it was derived, in words a reader can check.</param>
/// <param name="Absence">The component that is missing, or <c>null</c> when the value was produced.</param>
public sealed record ValuationDerivedValue(string Name, decimal? Value, string Basis, string? Absence);

/// <summary>
/// The quantities PIQ 09's methods read that the record does not hold directly (<c>WI-0242</c>): a market capitalisation
/// built from the last close and a share count, an enterprise value from that plus recorded debt less recorded cash, and
/// EBITDA from operating income plus depreciation and amortisation.
/// </summary>
/// <param name="MarketCapitalization">Last recorded close × the recorded share count.</param>
/// <param name="EnterpriseValue">Market capitalisation + recorded total debt − recorded cash and equivalents.</param>
/// <param name="Ebitda">Trailing-twelve-month operating income + depreciation and amortisation.</param>
public sealed record ValuationDerivations(
    ValuationDerivedValue MarketCapitalization,
    ValuationDerivedValue EnterpriseValue,
    ValuationDerivedValue Ebitda)
{
    /// <summary>Every derived figure, in the order the specification names them.</summary>
    public IReadOnlyList<ValuationDerivedValue> All => [MarketCapitalization, EnterpriseValue, Ebitda];
}

/// <summary>
/// Derives market capitalisation, enterprise value, EBITDA and the per-share conversion from recorded facts
/// (<c>WI-0242</c>, PIQ 09 §3.2). Pure: no clock, no I/O, no estimate.
/// </summary>
/// <remarks>
/// Nothing here invents an input. A component the filing does not carry leaves the derived figure <b>absent with the
/// missing component named</b> — never zero, never a smaller enterprise value that looks like a complete one — and the
/// provider's own market capitalisation is not consulted at all, because the snapshot endpoint is refused on this host
/// (<c>WI-0208</c>) and a figure from a source the platform cannot read is not evidence.
/// </remarks>
public static class ValuationDerivationCalculator
{
    /// <summary>Decimal places a derived money figure carries.</summary>
    public const int DecimalPlaces = 4;

    /// <summary>What the market-capitalisation basis says about the refused provider snapshot.</summary>
    public const string SnapshotNote =
        "the provider's own market capitalisation is not read (its snapshot endpoint is refused on this host), so this is the platform's derivation from recorded values";

    /// <summary>Derives the three figures from the aggregates.</summary>
    /// <param name="aggregates">The trailing-twelve-month aggregates and the recorded stocks.</param>
    /// <returns>One derived value per figure, each with its basis or its absence.</returns>
    public static ValuationDerivations Compute(ValuationAggregates aggregates)
    {
        ArgumentNullException.ThrowIfNull(aggregates);

        var marketCapitalization = MarketCapitalization(aggregates);
        var enterpriseValue = EnterpriseValue(aggregates, marketCapitalization);
        var ebitda = Ebitda(aggregates);

        return new ValuationDerivations(marketCapitalization, enterpriseValue, ebitda);
    }

    /// <summary>
    /// Converts a value to per-share terms with the share count the aggregates resolved, naming the source it used.
    /// </summary>
    /// <param name="name">The quantity being converted, for the served name.</param>
    /// <param name="value">The value to convert, or <c>null</c>.</param>
    /// <param name="aggregates">The aggregates carrying the resolved share count.</param>
    /// <returns>The per-share value, or the absence that stopped it.</returns>
    public static ValuationDerivedValue PerShare(string name, decimal? value, ValuationAggregates aggregates)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(aggregates);

        if (value is null)
        {
            return new ValuationDerivedValue(
                name,
                null,
                "divided by the recorded share count",
                $"'{name}' is not recorded, so there is nothing to divide.");
        }

        if (aggregates.SharesOutstanding is not > 0m)
        {
            return new ValuationDerivedValue(
                name,
                null,
                "divided by the recorded share count",
                "No share count is recorded: the statement carries none and net income ÷ EPS is not positive, so no per-share figure exists.");
        }

        return new ValuationDerivedValue(
            name,
            Round(value.Value / aggregates.SharesOutstanding.Value),
            $"divided by {aggregates.SharesSource ?? "the recorded share count"}",
            null);
    }

    private static ValuationDerivedValue MarketCapitalization(ValuationAggregates aggregates)
    {
        const string Name = "Market capitalization";
        var basis = $"the last recorded close × {(aggregates.SharesSource ?? "the share count")}; {SnapshotNote}";

        if (aggregates.LastClose is not > 0m)
        {
            return new ValuationDerivedValue(Name, null, basis, "No recorded close exists, so no market capitalisation can be derived.");
        }

        if (aggregates.SharesOutstanding is not > 0m)
        {
            return new ValuationDerivedValue(
                Name,
                null,
                basis,
                "No share count is recorded: the statement carries none and net income ÷ EPS is not positive.");
        }

        return new ValuationDerivedValue(
            Name,
            Round(aggregates.LastClose.Value * aggregates.SharesOutstanding.Value),
            basis,
            null);
    }

    private static ValuationDerivedValue EnterpriseValue(
        ValuationAggregates aggregates,
        ValuationDerivedValue marketCapitalization)
    {
        const string Name = "Enterprise value";
        const string Basis = "market capitalisation + recorded total debt − recorded cash and equivalents";

        if (marketCapitalization.Value is null)
        {
            return new ValuationDerivedValue(Name, null, Basis, $"The market capitalisation it starts from is absent: {marketCapitalization.Absence}");
        }

        var stocks = aggregates.Stocks;

        if (stocks?.TotalDebt is not { } debt)
        {
            return new ValuationDerivedValue(
                Name,
                null,
                Basis,
                "Total debt is not recorded for the latest period, so enterprise value cannot be computed — it is absent rather than a smaller figure that would look complete.");
        }

        if (stocks.CashAndEquivalents is not { } cash)
        {
            return new ValuationDerivedValue(
                Name,
                null,
                Basis,
                "Cash and equivalents are not recorded for the latest period, so enterprise value cannot be computed — it is absent rather than a larger figure that would look complete.");
        }

        return new ValuationDerivedValue(
            Name,
            Round(marketCapitalization.Value.Value + debt - cash),
            Basis,
            null);
    }

    private static ValuationDerivedValue Ebitda(ValuationAggregates aggregates)
    {
        const string Name = "EBITDA";
        const string Basis = "trailing-twelve-month operating income + depreciation and amortisation";

        if (aggregates.OperatingIncome is not { } operatingIncome)
        {
            return new ValuationDerivedValue(
                Name,
                null,
                Basis,
                "Operating income is not recorded for the trailing twelve months, so EBITDA cannot be computed.");
        }

        if (aggregates.DepreciationAndAmortization is not { } depreciation)
        {
            return new ValuationDerivedValue(
                Name,
                null,
                Basis,
                "Depreciation and amortisation are not recorded for the trailing twelve months, so EBITDA cannot be computed.");
        }

        return new ValuationDerivedValue(Name, Round(operatingIncome + depreciation), Basis, null);
    }

    private static decimal Round(decimal value) =>
        Math.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);
}
