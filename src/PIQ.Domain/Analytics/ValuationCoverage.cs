namespace PIQ.Domain.Analytics;

/// <summary>
/// Decides, per method, whether PIQ 09 §3 can be evaluated against the record as it stands (<c>WAVE-4.1</c>), and names
/// the fact that is missing when it cannot.
/// </summary>
/// <remarks>
/// The platform states a coverage rather than attempting a method and failing: a reader has to be able to tell "this
/// ticker pays no dividend" from "this build cannot read dividends". Every reason below is a fact about the record, not
/// about the request.
/// </remarks>
public static class ValuationCoverageCalculator
{
    /// <summary>Assesses every method against the computed aggregates.</summary>
    /// <param name="aggregates">The trailing-twelve-month aggregates and the price.</param>
    /// <returns>One coverage row per method, in the specification's order.</returns>
    public static IReadOnlyList<ValuationMethodCoverage> Assess(ValuationAggregates aggregates)
    {
        ArgumentNullException.ThrowIfNull(aggregates);

        return
        [
            AssessDiscountedCashFlow(aggregates),
            AssessPeerMultiples(aggregates),
            AssessDividendDiscount(aggregates),
            AssessAssetBased(aggregates),
        ];
    }

    private static ValuationMethodCoverage AssessDiscountedCashFlow(ValuationAggregates aggregates)
    {
        var missing = new List<string>(2);

        if (aggregates.FreeCashFlow is not > 0m)
        {
            missing.Add("a trailing-twelve-month free cash flow");
        }

        if (aggregates.SharesOutstanding is not > 0m)
        {
            missing.Add("a share count (net income ÷ EPS, both positive)");
        }

        return missing.Count == 0
            ? new ValuationMethodCoverage(
                ValuationMethods.DiscountedCashFlow,
                true,
                "The record supports a per-share value: free cash flow and a share count are both recorded.")
            : new ValuationMethodCoverage(
                ValuationMethods.DiscountedCashFlow,
                false,
                $"The record does not support a per-share value: it lacks {string.Join(" and ", missing)}.");
    }

    private static ValuationMethodCoverage AssessPeerMultiples(ValuationAggregates aggregates)
    {
        var missing = new List<string>(2);

        if (aggregates.Eps is not > 0m && aggregates.Revenue is not > 0m)
        {
            missing.Add("a trailing-twelve-month EPS or revenue");
        }

        if (aggregates.SharesOutstanding is not > 0m)
        {
            missing.Add("a share count (net income ÷ EPS, both positive)");
        }

        return missing.Count == 0
            ? new ValuationMethodCoverage(
                ValuationMethods.PeerMultiples,
                true,
                "The company side of the multiple is recorded; the peer cohort is read separately and needs three assessable peers.")
            : new ValuationMethodCoverage(
                ValuationMethods.PeerMultiples,
                false,
                $"The record does not support a multiple: it lacks {string.Join(" and ", missing)}.");
    }

    private static ValuationMethodCoverage AssessDividendDiscount(ValuationAggregates aggregates) =>
        aggregates.DividendsPerShare is > 0m
            ? new ValuationMethodCoverage(
                ValuationMethods.DividendDiscount,
                true,
                "Dividends are recorded over the trailing twelve months; a discount rate and a dividend growth rate remain the analyst's to state.")
            : new ValuationMethodCoverage(
                ValuationMethods.DividendDiscount,
                false,
                "No dividend is recorded for this ticker in the trailing twelve months. A non-payer is not valued at zero: the model does not apply to it.");

    // The balance-sheet facts land in WAVE-4.2 and are read as stocks from the latest period (WI-0242): the floor is
    // assessable exactly when that period carries both sides of the balance sheet and a share count to divide by.
    private static ValuationMethodCoverage AssessAssetBased(ValuationAggregates aggregates)
    {
        var stocks = aggregates.Stocks;
        var missing = new List<string>(3);

        if (stocks?.TotalAssets is not > 0m)
        {
            missing.Add("total assets");
        }

        if (stocks?.TotalLiabilities is not > 0m)
        {
            missing.Add("total liabilities");
        }

        if (aggregates.SharesOutstanding is not > 0m)
        {
            missing.Add("a share count");
        }

        return missing.Count == 0
            ? new ValuationMethodCoverage(
                ValuationMethods.AssetBased,
                true,
                "The record supports a net tangible floor from the latest period's total assets and total liabilities and a share count; preferred equity and intangibles remain the analyst's to state.")
            : new ValuationMethodCoverage(
                ValuationMethods.AssetBased,
                false,
                $"The record does not support a net tangible floor: the latest recorded period lacks {string.Join(", ", missing)}.");
    }
}
