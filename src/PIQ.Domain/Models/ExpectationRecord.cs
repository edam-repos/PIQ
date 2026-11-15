namespace PIQ.Domain.Models;

/// <summary>
/// Expectation record supporting expectation governance (PIQ 05, Domain 14 - Expectations Framework).
/// Expectations are recorded separately from facts so that variance can be measured on realization.
/// Examples: revenue, earnings, price target, growth and dividend expectations.
/// </summary>
public class ExpectationRecord
{
    /// <summary>Date the expectation was recorded.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Expectation category (Revenue, Earnings, PriceTarget, Growth, Dividend, ...).</summary>
    public string ExpectationType { get; set; } = string.Empty;

    /// <summary>Expected value at the time the expectation was set.</summary>
    public decimal ExpectedValue { get; set; }

    /// <summary>Realized value once the outcome is known.</summary>
    public decimal ActualValue { get; set; }

    /// <summary>Difference between the realized and expected value.</summary>
    public decimal Variance { get; set; }

    /// <summary>Lifecycle status of the expectation (Open, Realized, Missed, Exceeded).</summary>
    public string Status { get; set; } = string.Empty;
}
