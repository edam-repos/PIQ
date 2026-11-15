namespace PIQ.Domain.Models;

/// <summary>
/// Daily market data supporting charts, seasonality and IPO-to-present price history
/// (PIQ 05, Domain 8 - Daily Market Data).
/// </summary>
public class TradeBar
{
    /// <summary>Trading date of the bar.</summary>
    public DateTime TradingDate { get; set; }

    /// <summary>Opening price.</summary>
    public decimal Open { get; set; }

    /// <summary>Intraday high price.</summary>
    public decimal High { get; set; }

    /// <summary>Intraday low price.</summary>
    public decimal Low { get; set; }

    /// <summary>Closing price.</summary>
    public decimal Close { get; set; }

    /// <summary>Split and dividend adjusted closing price.</summary>
    public decimal AdjustedClose { get; set; }

    /// <summary>Shares traded during the session.</summary>
    public long Volume { get; set; }

    /// <summary>Dividend paid on the trading date, if any.</summary>
    public decimal Dividend { get; set; }

    /// <summary>Split ratio applied on the trading date, if any.</summary>
    public decimal SplitRatio { get; set; }
}
