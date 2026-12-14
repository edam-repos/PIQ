using System.Globalization;
using System.Text.Json;
using PIQ.Domain.Connectors;
using PIQ.Domain.Models;
using PIQ.Domain.Normalization;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>
/// Reads Yahoo Finance payloads (chart v8, quote v7, search v1) into canonical market data. Yahoo is the
/// only place these field names appear; downstream code sees <see cref="TradeBar"/>,
/// <see cref="MarketStatistics"/> and <see cref="SecurityIdentity"/> (PIQ 07 §5.1).
/// </summary>
public sealed class YahooPayloadReader : IProviderPayloadReader
{
    /// <summary>Provider identifier this reader serves.</summary>
    public const string ProviderId = "yahoo";

    /// <inheritdoc />
    public bool CanRead(string providerId, DataCategory category) =>
        string.Equals(providerId, ProviderId, StringComparison.OrdinalIgnoreCase) &&
        category == DataCategory.MarketData;

    /// <inheritdoc />
    public NormalizationOutcome Read(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Dataset switch
        {
            ProviderDatasets.YahooDailyBars => ReadDailyBars(response),
            ProviderDatasets.YahooQuote => ReadQuote(response),
            ProviderDatasets.YahooTickerProfile => ReadTickerProfile(response),
            ProviderDatasets.YahooOptionChain => ReadOptionChain(response),
            _ => throw new ProviderPayloadException(
                $"Yahoo dataset '{response.Dataset}' has no reader. Known datasets: " +
                $"'{ProviderDatasets.YahooDailyBars}', '{ProviderDatasets.YahooQuote}', '{ProviderDatasets.YahooTickerProfile}'."),
        };
    }

    private static NormalizationOutcome ReadDailyBars(ProviderResponse response)
    {
        using var document = Parse(response);
        var chart = document.RootElement.GetProperty("chart");

        var error = ProviderPayload.PropertyOrNull(chart, "error");
        if (error is { ValueKind: not JsonValueKind.Null })
        {
            throw new ProviderPayloadException($"Yahoo chart returned an error: {error.Value.GetRawText()}");
        }

        var result = ProviderPayload.FirstOrNull(ProviderPayload.PropertyOrNull(chart, "result"))
            ?? throw new ProviderPayloadException("Yahoo chart payload carries no result element.");

        var meta = ProviderPayload.PropertyOrNull(result, "meta");
        var symbol = meta is { } metaElement ? metaElement.GetStringOrNull("symbol") ?? string.Empty : string.Empty;
        symbol = string.IsNullOrEmpty(symbol) ? response.Symbol ?? string.Empty : symbol;

        var timestamps = ProviderPayload.PropertyOrNull(result, "timestamp");
        if (timestamps is not { ValueKind: JsonValueKind.Array } timestampArray)
        {
            throw new ProviderPayloadException(
                $"Yahoo chart payload for '{symbol}' carries no timestamp array.");
        }

        var indicators = result.GetProperty("indicators");
        var quote = ProviderPayload.FirstOrNull(ProviderPayload.PropertyOrNull(indicators, "quote"))
            ?? throw new ProviderPayloadException($"Yahoo chart payload for '{symbol}' carries no quote series.");

        var adjustedCloses = ProviderPayload.FirstOrNull(ProviderPayload.PropertyOrNull(indicators, "adjclose"));
        var adjusted = adjustedCloses is { } adjustedElement
            ? ProviderPayload.PropertyOrNull(adjustedElement, "adjclose")
            : null;

        var dividends = BuildEventMap(result, "dividends", "amount");
        var splits = BuildEventMap(result, "splits", "numerator", "denominator");

        var bars = new List<TradeBar>();
        var warnings = new List<string>();
        var index = 0;

        foreach (var timestampElement in timestampArray.EnumerateArray())
        {
            var instant = ProviderValues.FromUnixSeconds(ProviderValues.ReadInt64(timestampElement));

            if (instant is null)
            {
                warnings.Add($"Bar {index}: timestamp '{timestampElement.GetRawText()}' is not a UNIX instant.");
                index++;
                continue;
            }

            var tradingDate = DateOnly.FromDateTime(instant.Value.UtcDateTime);
            var close = SeriesValueAt(quote, "close", index);

            if (close is null)
            {
                warnings.Add($"Bar {index} ({tradingDate:yyyy-MM-dd}): no close price; row skipped.");
                index++;
                continue;
            }

            var open = SeriesValueAt(quote, "open", index) ?? close.Value;
            var high = SeriesValueAt(quote, "high", index) ?? close.Value;
            var low = SeriesValueAt(quote, "low", index) ?? close.Value;
            var volume = SeriesValueAt(quote, "volume", index) ?? 0m;
            var adjustedClose = IndexValueAt(adjusted, index) ?? close.Value;

            bars.Add(new TradeBar
            {
                TradingDate = tradingDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                Open = open,
                High = high,
                Low = low,
                Close = close.Value,
                AdjustedClose = adjustedClose,
                Volume = (long)volume,
                Dividend = dividends.TryGetValue(tradingDate, out var dividend) ? dividend : 0m,
                SplitRatio = splits.TryGetValue(tradingDate, out var split) ? split : 0m,
            });

            index++;
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            TradeBars = bars,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"yahoo-chart-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static NormalizationOutcome ReadQuote(ProviderResponse response)
    {
        using var document = Parse(response);
        var root = document.RootElement;

        var quoteResponse = ProviderPayload.PropertyOrNull(root, "quoteResponse");
        var error = quoteResponse is { } quoteRoot
            ? ProviderPayload.PropertyOrNull(quoteRoot, "error")
            : null;

        if (error is { ValueKind: not JsonValueKind.Null })
        {
            throw new ProviderPayloadException($"Yahoo quote returned an error: {error.Value.GetRawText()}");
        }

        var quote = ProviderPayload.FirstOrNull(
            ProviderPayload.PropertyOrNull(quoteResponse ?? root, "result"))
            ?? throw new ProviderPayloadException(
                $"Yahoo quote payload for '{response.Symbol}' carries no result element.");

        var symbol = quote.GetStringOrNull("symbol") ?? response.Symbol ?? string.Empty;

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            MarketStatistics = new MarketStatistics
            {
                PreviousClose = quote.GetDecimalOrZero("regularMarketPreviousClose"),
                Open = quote.GetDecimalOrZero("regularMarketOpen"),
                Bid = quote.GetDecimalOrZero("bid"),
                Ask = quote.GetDecimalOrZero("ask"),
                YearHigh = quote.GetDecimalOrZero("fiftyTwoWeekHigh"),
                YearLow = quote.GetDecimalOrZero("fiftyTwoWeekLow"),
                MarketCap = quote.GetDecimalOrZero("marketCap"),
                Beta = quote.GetDecimalOrZero("beta"),
                PERatio = quote.GetDecimalOrZero("trailingPE"),
                EPS = quote.GetDecimalOrZero("epsTrailingTwelveMonths"),
                DividendYield = quote.GetDecimalOrZero("dividendYield"),
                TargetPrice = quote.GetDecimalOrZero("targetMeanPrice"),
            },
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"yahoo-quote-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
        };
    }

    private static NormalizationOutcome ReadTickerProfile(ProviderResponse response)
    {
        using var document = Parse(response);
        var quote = ProviderPayload.FirstOrNull(
            ProviderPayload.PropertyOrNull(document.RootElement, "quotes"))
            ?? throw new ProviderPayloadException(
                $"Yahoo search payload for '{response.Symbol}' carries no quotes element.");

        var symbol = quote.GetStringOrNull("symbol") ?? response.Symbol ?? string.Empty;

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            Identity = new SecurityIdentity
            {
                Symbol = ProviderValues.Truncate(symbol, 32),
                CompanyName = ProviderValues.Truncate(
                    quote.GetStringOrNull("longname") ?? quote.GetStringOrNull("shortname") ?? symbol,
                    256),
                Exchange = ProviderValues.Truncate(
                    quote.GetStringOrNull("exchDisp") ?? quote.GetStringOrNull("exchange"),
                    128),
                AssetType = ProviderPayload.CanonicalAssetType(quote.GetStringOrNull("quoteType")),
                Sector = ProviderValues.Truncate(quote.GetStringOrNull("sector"), 128),
                Industry = ProviderValues.Truncate(quote.GetStringOrNull("industry"), 128),
                Country = string.Empty,
                Currency = string.Empty,
                IsActive = true,
            },
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"yahoo-profile-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
        };
    }

    private static JsonDocument Parse(ProviderResponse response)
    {
        if (response.Format != ProviderPayloadFormat.Json)
        {
            throw new ProviderPayloadException(
                $"Yahoo payload for dataset '{response.Dataset}' is '{response.Format}', not JSON.");
        }

        try
        {
            return JsonDocument.Parse(response.Payload);
        }
        catch (JsonException exception)
        {
            throw new ProviderPayloadException(
                $"Yahoo payload for dataset '{response.Dataset}' is not valid JSON: {exception.Message}",
                exception);
        }
    }

    /// <summary>
    /// Reads a listed option chain (<c>WAVE-5.2</c>, <c>WI-0301</c>): each call and put becomes an
    /// <see cref="OptionContract"/>, carrying the provider's own premium, volume, open interest and implied volatility. A contract
    /// without an expiry is skipped with a warning, so the chain never silently loses a row.
    /// </summary>
    private static NormalizationOutcome ReadOptionChain(ProviderResponse response)
    {
        using var document = Parse(response);
        var chain = document.RootElement.GetProperty("optionChain");
        var error = ProviderPayload.PropertyOrNull(chain, "error");
        if (error is { ValueKind: not JsonValueKind.Null })
        {
            throw new ProviderPayloadException($"Yahoo option chain returned an error: {error.Value.GetRawText()}");
        }

        var result = ProviderPayload.FirstOrNull(ProviderPayload.PropertyOrNull(chain, "result"))
            ?? throw new ProviderPayloadException("Yahoo option chain payload carries no result element.");
        var symbol = ProviderPayload.PropertyOrNull(result, "underlyingSymbol") is { ValueKind: JsonValueKind.String } underlying
            ? underlying.GetString() ?? response.Symbol ?? string.Empty
            : response.Symbol ?? string.Empty;

        var warnings = new List<string>();
        var contracts = new List<OptionContract>();

        if (ProviderPayload.PropertyOrNull(result, "options") is { ValueKind: JsonValueKind.Array } buckets)
        {
            foreach (var bucket in buckets.EnumerateArray())
            {
                ReadContracts(bucket, "calls", "Call", contracts, warnings);
                ReadContracts(bucket, "puts", "Put", contracts, warnings);
            }
        }

        if (contracts.Count == 0)
        {
            warnings.Add("Yahoo option chain carried no usable contract: every listed contract lacked an expiry, or the chain was empty.");
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            OptionContracts = contracts,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"yahoo-option-chain-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static void ReadContracts(
        JsonElement bucket,
        string propertyName,
        string optionType,
        List<OptionContract> contracts,
        List<string> warnings)
    {
        var list = ProviderPayload.PropertyOrNull(bucket, propertyName);
        if (list is not { ValueKind: JsonValueKind.Array } entries)
        {
            return;
        }

        foreach (var contract in entries.EnumerateArray())
        {
            var expiration = ReadExpiry(contract);
            var contractId = contract.GetStringOrNull("contractSymbol");

            if (expiration is null)
            {
                warnings.Add($"Skipped an option contract without an expiry ({contractId ?? optionType}).");
                continue;
            }

            contracts.Add(new OptionContract
            {
                ContractId = contractId ?? $"{optionType}-{contract.GetDecimalOrZero("strike")}-{expiration:yyyyMMdd}",
                OptionType = optionType,
                Strike = contract.GetDecimalOrZero("strike"),
                ExpirationDate = expiration.Value,
                Bid = contract.GetDecimalOrZero("bid"),
                Ask = contract.GetDecimalOrZero("ask"),
                LastPrice = contract.GetDecimalOrZero("lastPrice"),
                Volume = (long)contract.GetDecimalOrZero("volume"),
                OpenInterest = (long)contract.GetDecimalOrZero("openInterest"),
                ImpliedVolatility = contract.GetDecimalOrZero("impliedVolatility"),
            });
        }
    }

    private static DateTime? ReadExpiry(JsonElement contract)
    {
        if (ProviderPayload.PropertyOrNull(contract, "expiration") is { } expiry &&
            expiry.TryGetInt64(out var seconds) &&
            seconds > 0)
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
        }

        return null;
    }

    private static decimal? SeriesValueAt(JsonElement series, string propertyName, int index)
    {
        var property = ProviderPayload.PropertyOrNull(series, propertyName);

        return IndexValueAt(property, index);
    }

    private static decimal? IndexValueAt(JsonElement? array, int index)
    {
        if (array is not { ValueKind: JsonValueKind.Array } values || index >= values.GetArrayLength())
        {
            return null;
        }

        return ProviderValues.ReadDecimal(values[index]);
    }

    /// <summary>
    /// Reads Yahoo's <c>events</c> buckets (dividends, splits), which are keyed by the UNIX instant of the
    /// event and carry the value either as <c>amount</c> or as a <c>numerator</c>/<c>denominator</c> pair.
    /// </summary>
    private static Dictionary<DateOnly, decimal> BuildEventMap(
        JsonElement result,
        string eventName,
        params string[] valueNames)
    {
        var map = new Dictionary<DateOnly, decimal>();
        var events = ProviderPayload.PropertyOrNull(result, "events");
        var bucket = events is { } eventElement
            ? ProviderPayload.PropertyOrNull(eventElement, eventName)
            : null;

        if (bucket is not { ValueKind: JsonValueKind.Object } entries)
        {
            return map;
        }

        foreach (var entry in entries.EnumerateObject())
        {
            var seconds = long.TryParse(entry.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var key)
                ? key
                : ProviderValues.ReadInt64(entry.Value);

            var instant = ProviderValues.FromUnixSeconds(seconds);

            if (instant is null)
            {
                continue;
            }

            var value = valueNames.Length == 1
                ? entry.Value.GetDecimalOrNull(valueNames[0])
                : Combine(entry.Value, valueNames);

            if (value is { } amount)
            {
                map[DateOnly.FromDateTime(instant.Value.UtcDateTime)] = amount;
            }
        }

        return map;
    }

    private static decimal? Combine(JsonElement element, string[] valueNames)
    {
        var numerator = element.GetDecimalOrNull(valueNames[0]);
        var denominator = element.GetDecimalOrNull(valueNames[1]);

        return numerator is { } n && denominator is { } d && d != 0m ? n / d : null;
    }
}
