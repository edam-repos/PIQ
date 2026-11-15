namespace PIQ.Domain.Models;

/// <summary>
/// Options intelligence: contract chain data, pricing and Greeks used for strategy evaluation
/// (PIQ 05, Domain 10 - Options Intelligence).
/// </summary>
public class OptionContract
{
    /// <summary>Provider or internally assigned contract identifier.</summary>
    public string ContractId { get; set; } = string.Empty;

    /// <summary>Option type (Call or Put).</summary>
    public string OptionType { get; set; } = string.Empty;

    /// <summary>Strike price.</summary>
    public decimal Strike { get; set; }

    /// <summary>Contract expiration date.</summary>
    public DateTime ExpirationDate { get; set; }

    /// <summary>Current bid premium.</summary>
    public decimal Bid { get; set; }

    /// <summary>Current ask premium.</summary>
    public decimal Ask { get; set; }

    /// <summary>Last traded premium.</summary>
    public decimal LastPrice { get; set; }

    /// <summary>Contracts traded during the session.</summary>
    public long Volume { get; set; }

    /// <summary>Open interest for the contract.</summary>
    public long OpenInterest { get; set; }

    /// <summary>Implied volatility of the contract.</summary>
    public decimal ImpliedVolatility { get; set; }

    /// <summary>Delta sensitivity of the contract price to the underlying.</summary>
    public decimal Delta { get; set; }

    /// <summary>Gamma sensitivity of delta to the underlying.</summary>
    public decimal Gamma { get; set; }

    /// <summary>Theta time decay sensitivity.</summary>
    public decimal Theta { get; set; }

    /// <summary>Vega volatility sensitivity.</summary>
    public decimal Vega { get; set; }

    /// <summary>Rho interest rate sensitivity.</summary>
    public decimal Rho { get; set; }
}
