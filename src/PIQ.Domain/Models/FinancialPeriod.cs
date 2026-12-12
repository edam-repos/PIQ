namespace PIQ.Domain.Models;

/// <summary>
/// Historical financial statement period derived from the master historical financial parameters
/// (PIQ 05, Domain 4 - Historical Financial Statements). Facts only; estimates live in
/// <see cref="ConsensusPeriod"/>.
/// </summary>
public class FinancialPeriod
{
    /// <summary>Authoritative identifier for the period record.</summary>
    public Guid FinancialPeriodId { get; set; }

    /// <summary>Last day of the reporting period.</summary>
    public DateTime PeriodEndDate { get; set; }

    /// <summary>Fiscal quarter label (Q1..Q4).</summary>
    public string FiscalQuarter { get; set; } = string.Empty;

    /// <summary>Fiscal year label.</summary>
    public string FiscalYear { get; set; } = string.Empty;

    /// <summary>Total revenue for the period.</summary>
    public decimal Revenue { get; set; }

    /// <summary>Gross profit for the period.</summary>
    public decimal GrossProfit { get; set; }

    /// <summary>Gross margin expressed as a percentage.</summary>
    public decimal GrossMarginPercent { get; set; }

    /// <summary>Operating income for the period.</summary>
    public decimal OperatingIncome { get; set; }

    /// <summary>Net income for the period.</summary>
    public decimal NetIncome { get; set; }

    /// <summary>Net income margin expressed as a percentage.</summary>
    public decimal NetIncomeMarginPercent { get; set; }

    /// <summary>Earnings per share for the period.</summary>
    public decimal EPS { get; set; }

    /// <summary>Research and development expense for the period.</summary>
    public decimal RDExpense { get; set; }

    /// <summary>Capital expenditure for the period.</summary>
    public decimal CapEx { get; set; }

    /// <summary>Free cash flow for the period.</summary>
    public decimal FreeCashFlow { get; set; }

    /// <summary>Cost of goods sold for the period.</summary>
    public decimal COGS { get; set; }

    /// <summary>Company-issued guidance growth percentage for the forward period.</summary>
    public decimal GuidanceGrowthPercent { get; set; }

    /// <summary>
    /// Total assets recorded for the period, or <c>null</c> when the filing did not carry the fact
    /// (<c>WAVE-4.2</c>, <c>DEC-174</c>). Nullable on purpose: a defaulted zero would claim a filed zero the record
    /// cannot prove, and the asset-based floor would silently become "assets are zero".
    /// </summary>
    public decimal? TotalAssets { get; set; }

    /// <summary>Total liabilities recorded for the period, or <c>null</c> when the filing did not carry the fact.</summary>
    public decimal? TotalLiabilities { get; set; }

    /// <summary>
    /// Total debt recorded for the period — the long-term and current borrowings the filing reports, or <c>null</c>
    /// when neither is recorded.
    /// </summary>
    public decimal? TotalDebt { get; set; }

    /// <summary>Cash and cash equivalents recorded for the period, or <c>null</c> when the filing did not carry it.</summary>
    public decimal? CashAndEquivalents { get; set; }

    /// <summary>
    /// Depreciation and amortisation recorded for the period, or <c>null</c> when the filing did not carry it. It is what
    /// turns operating income into EBITDA (<c>WAVE-4.2</c>).
    /// </summary>
    public decimal? DepreciationAndAmortization { get; set; }

    /// <summary>
    /// Shares outstanding recorded for the period, or <c>null</c> when the filing did not carry it. When the record holds
    /// it, it replaces the net-income ÷ EPS derivation; when it does not, that derivation is what a valuation reads.
    /// </summary>
    public decimal? SharesOutstanding { get; set; }

    /// <summary>
    /// Dividends declared per share for the period, or <c>null</c> when the filing did not carry it. The bar events remain
    /// the first source; this is the statement-level cross-check for the dividend discount model.
    /// </summary>
    public decimal? DividendsPerShare { get; set; }
}
