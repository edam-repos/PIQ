using PIQ.Domain.Connectors;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>Dataset names emitted by connectors and recognized by readers. One vocabulary, no drift.</summary>
public static class ProviderDatasets
{
    /// <summary>Yahoo end-of-day bars.</summary>
    public const string YahooDailyBars = "eod-bars";

    /// <summary>Yahoo quote snapshot.</summary>
    public const string YahooQuote = "quote";

    /// <summary>Yahoo ticker profile and classification.</summary>
    public const string YahooTickerProfile = "ticker-profile";

    /// <summary>Yahoo listed option chain (<c>WAVE-5.2</c>, <c>WI-0301</c>).</summary>
    public const string YahooOptionChain = "option-chain";

    /// <summary>Finnhub quote snapshot.</summary>
    public const string FinnhubQuote = "quote";

    /// <summary>Finnhub company profile.</summary>
    public const string FinnhubProfile = "company-profile";

    /// <summary>Finnhub general market news.</summary>
    public const string FinnhubMarketNews = "market-news";

    /// <summary>SEC XBRL company facts.</summary>
    public const string SecCompanyFacts = "company-facts";

    /// <summary>SEC XBRL instance document carrying segment facts.</summary>
    public const string SecSegmentInstance = "segment-instance";

    /// <summary>SEC filing index (submissions).</summary>
    public const string SecFilingsIndex = "filings-index";

    /// <summary>FRED series observations.</summary>
    public const string FredObservations = "series-observations";

    /// <summary>RSS or Atom news feed.</summary>
    public const string RssFeed = "rss-feed";
}

/// <summary>
/// Raised when a provider payload cannot be read. The message names the provider and the reason, because
/// a payload that silently maps to nothing is indistinguishable from "the market had no data" (PIQ 07 §2).
/// </summary>
public sealed class ProviderPayloadException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What could not be read and why.</param>
    public ProviderPayloadException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with an inner cause.</summary>
    /// <param name="message">What could not be read and why.</param>
    /// <param name="innerException">Underlying parse or transport failure.</param>
    public ProviderPayloadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Small helpers shared by readers that quote provider identifiers in messages.</summary>
internal static class ProviderPayload
{
    /// <summary>Returns a property of an object element, or <c>null</c> when the element is not an object.</summary>
    public static System.Text.Json.JsonElement? PropertyOrNull(
        System.Text.Json.JsonElement element,
        string propertyName) =>
        element.ValueKind == System.Text.Json.JsonValueKind.Object &&
        element.TryGetProperty(propertyName, out var value)
            ? value
            : null;

    /// <summary>Returns the first array element, or <c>null</c> when the element is not a non-empty array.</summary>
    public static System.Text.Json.JsonElement? FirstOrNull(System.Text.Json.JsonElement? element) =>
        element is { ValueKind: System.Text.Json.JsonValueKind.Array } array && array.GetArrayLength() > 0
            ? array[0]
            : null;

    /// <summary>Maps a provider asset-class string to the canonical vocabulary used by PIQ 05.</summary>
    public static string CanonicalAssetType(string? providerType) => providerType?.ToUpperInvariant() switch
    {
        "EQUITY" or "STOCK" or "COMMON STOCK" => "Stock",
        "ETF" or "EXCHANGE TRADED FUND" => "ETF",
        "MUTUALFUND" or "MUTUAL FUND" => "Fund",
        "OPTION" => "Option",
        "BOND" or "FIXED INCOME" => "Bond",
        null => "Stock",
        _ => "Stock",
    };
}
