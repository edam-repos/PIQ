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
}
