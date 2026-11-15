namespace PIQ.Domain.Models;

/// <summary>
/// Market snapshot metrics for the security (PIQ 05, Domain 9 - Market Statistics).
/// </summary>
public class MarketStatistics
{
    /// <summary>Previous session closing price.</summary>
    public decimal PreviousClose { get; set; }

    /// <summary>Current session opening price.</summary>
    public decimal Open { get; set; }

    /// <summary>Current bid price.</summary>
    public decimal Bid { get; set; }

    /// <summary>Current ask price.</summary>
    public decimal Ask { get; set; }

    /// <summary>Fifty-two week high.</summary>
    public decimal YearHigh { get; set; }

    /// <summary>Fifty-two week low.</summary>
    public decimal YearLow { get; set; }

    /// <summary>Market capitalization.</summary>
    public decimal MarketCap { get; set; }

    /// <summary>Beta relative to the broader market.</summary>
    public decimal Beta { get; set; }

    /// <summary>Price to earnings ratio.</summary>
    public decimal PERatio { get; set; }

    /// <summary>Trailing earnings per share.</summary>
    public decimal EPS { get; set; }

    /// <summary>Dividend yield expressed as a percentage.</summary>
    public decimal DividendYield { get; set; }

    /// <summary>Analyst consensus target price.</summary>
    public decimal TargetPrice { get; set; }
}
