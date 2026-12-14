using System.Globalization;
using System.Text.Json;
using PIQ.Domain.Connectors;
using PIQ.Domain.Models;
using PIQ.Domain.Normalization;
using PIQ.Domain.Search;
using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>
/// Reads Finnhub payloads (quote, profile2, general market news) into canonical market data and news
/// intelligence. Quotes populate the snapshot fields PIQ 05 models; a current price is preserved in the
/// quote's provenance-backed ingestion record rather than invented into a field the model does not have.
/// </summary>
public sealed class FinnhubPayloadReader : IProviderPayloadReader
{
    /// <summary>Provider identifier this reader serves.</summary>
    public const string ProviderId = "finnhub";

    /// <inheritdoc />
    public bool CanRead(string providerId, DataCategory category) =>
        string.Equals(providerId, ProviderId, StringComparison.OrdinalIgnoreCase) &&
        category is DataCategory.MarketData or DataCategory.News;

    /// <inheritdoc />
    public NormalizationOutcome Read(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Dataset switch
        {
            ProviderDatasets.FinnhubQuote => ReadQuote(response),
            ProviderDatasets.FinnhubProfile => ReadProfile(response),
            ProviderDatasets.FinnhubMarketNews => ReadMarketNews(response),
            _ => throw new ProviderPayloadException(
                $"Finnhub dataset '{response.Dataset}' has no reader. Known datasets: " +
                $"'{ProviderDatasets.FinnhubQuote}', '{ProviderDatasets.FinnhubProfile}', '{ProviderDatasets.FinnhubMarketNews}'."),
        };
    }

    private static NormalizationOutcome ReadQuote(ProviderResponse response)
    {
        using var document = Parse(response);
        var quote = document.RootElement;

        if (quote.ValueKind != JsonValueKind.Object)
        {
            throw new ProviderPayloadException(
                $"Finnhub quote payload for '{response.Symbol}' is not a JSON object.");
        }

        var previousClose = quote.GetDecimalOrNull("pc");
        var open = quote.GetDecimalOrNull("o");

        var warnings = new List<string>();
        if (previousClose is null)
        {
            warnings.Add("Finnhub quote carries no previous close ('pc'); the snapshot keeps zero for it.");
        }

        if (open is null)
        {
            warnings.Add("Finnhub quote carries no session open ('o'); the snapshot keeps zero for it.");
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = response.Symbol,
            MarketStatistics = new MarketStatistics
            {
                PreviousClose = previousClose ?? 0m,
                Open = open ?? 0m,
            },
            Warnings = warnings,
        };
    }

    private static NormalizationOutcome ReadProfile(ProviderResponse response)
    {
        using var document = Parse(response);
        var profile = document.RootElement;

        var symbol = profile.GetStringOrNull("ticker") ?? response.Symbol ?? string.Empty;
        var ipo = ProviderValues.ParseDate(profile.GetStringOrNull("ipo"));

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            Identity = new SecurityIdentity
            {
                Symbol = ProviderValues.Truncate(symbol, 32),
                CompanyName = ProviderValues.Truncate(profile.GetStringOrNull("name") ?? symbol, 256),
                Exchange = ProviderValues.Truncate(profile.GetStringOrNull("exchange"), 128),
                AssetType = "Stock",
                Sector = string.Empty,
                Industry = ProviderValues.Truncate(profile.GetStringOrNull("finnhubIndustry"), 128),
                Country = ProviderValues.Truncate(profile.GetStringOrNull("country"), 128),
                Currency = ProviderValues.Truncate(profile.GetStringOrNull("currency"), 32),
                IPODate = ipo is { } ipoDate
                    ? ipoDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                    : default,
                IsActive = true,
            },
        };
    }

    private static NormalizationOutcome ReadMarketNews(ProviderResponse response)
    {
        using var document = Parse(response);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Array)
        {
            throw new ProviderPayloadException("Finnhub market news payload is not a JSON array.");
        }

        var news = new List<NewsItem>();
        var documents = new List<KnowledgeSearchDocument>();
        var warnings = new List<string>();
        var index = 0;

        foreach (var article in root.EnumerateArray())
        {
            var headline = article.GetStringOrNull("headline");
            var publishedAt = ProviderValues.FromUnixSeconds(ProviderValues.ReadInt64(
                ProviderPayload.PropertyOrNull(article, "datetime") ?? default));

            if (string.IsNullOrWhiteSpace(headline) || publishedAt is null)
            {
                warnings.Add($"Article {index}: missing headline or publication instant; item skipped.");
                index++;
                continue;
            }

            var summary = ProviderValues.StripMarkup(article.GetStringOrNull("summary"));
            var provider = article.GetStringOrNull("source") ?? ProviderId;
            var category = article.GetStringOrNull("category") ?? "News";
            var url = article.GetStringOrNull("url");
            var symbol = article.GetStringOrNull("related");

            news.Add(new NewsItem
            {
                PublishedDate = publishedAt.Value.UtcDateTime,
                Source = ProviderValues.Truncate(provider, 256),
                Headline = ProviderValues.Truncate(headline, 256),
                Summary = ProviderValues.Truncate(summary, 4000),
                Sentiment = "Unclassified",
                Category = ProviderValues.Truncate(category, 128),
            });

            documents.Add(new KnowledgeSearchDocument
            {
                Id = DeterministicGuid.Create($"{ProviderId}|market-news|{article.GetStringOrNull("id") ?? headline}"),
                SourceType = SearchSourceType.News,
                Symbol = ProviderValues.Truncate(symbol, 32),
                Title = ProviderValues.Truncate(headline, 256),
                Body = string.IsNullOrWhiteSpace(summary) ? headline : summary,
                Provider = ProviderId,
                SourceUri = url,
                PublishedAt = publishedAt.Value.UtcDateTime,
                MetadataJson = JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    ["category"] = category,
                    ["source"] = provider,
                    ["sentiment"] = "Unclassified",
                }),
            });

            index++;
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = response.Symbol,
            News = news,
            SearchDocuments = documents,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"finnhub-market-news-{response.Provenance.RetrievedAt.UtcDateTime:yyyyMMddHHmmss}.json",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static JsonDocument Parse(ProviderResponse response)
    {
        if (response.Format != ProviderPayloadFormat.Json)
        {
            throw new ProviderPayloadException(
                $"Finnhub payload for dataset '{response.Dataset}' is '{response.Format}', not JSON.");
        }

        try
        {
            return JsonDocument.Parse(response.Payload);
        }
        catch (JsonException exception)
        {
            throw new ProviderPayloadException(
                $"Finnhub payload for dataset '{response.Dataset}' is not valid JSON: {exception.Message}",
                exception);
        }
    }
}

/// <summary>
/// Reads FRED observation payloads into industry/macroeconomic events. A macro series is context, not a
/// company fact, so it lands on <see cref="IndustryEvent"/> with its value in the summary and its series
/// identifier in the title (PIQ 07 §4, §5).
/// </summary>
public sealed class FredPayloadReader : IProviderPayloadReader
{
    /// <summary>Provider identifier this reader serves.</summary>
    public const string ProviderId = "fred";

    /// <inheritdoc />
    public bool CanRead(string providerId, DataCategory category) =>
        string.Equals(providerId, ProviderId, StringComparison.OrdinalIgnoreCase) &&
        category == DataCategory.Macroeconomic;

    /// <inheritdoc />
    public NormalizationOutcome Read(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (response.Dataset != ProviderDatasets.FredObservations)
        {
            throw new ProviderPayloadException(
                $"FRED dataset '{response.Dataset}' has no reader. Known datasets: '{ProviderDatasets.FredObservations}'.");
        }

        using var document = Parse(response);
        var root = document.RootElement;
        var seriesId = response.Symbol ?? "unknown-series";

        var observations = ProviderPayload.PropertyOrNull(root, "observations")
            ?? throw new ProviderPayloadException(
                $"FRED payload for '{seriesId}' carries no observations element.");

        var events = new List<IndustryEvent>();
        var warnings = new List<string>();
        var index = 0;

        foreach (var observation in observations.EnumerateArray())
        {
            var date = ProviderValues.ParseDate(observation.GetStringOrNull("date"));
            var value = observation.GetStringOrNull("value");

            if (date is null)
            {
                warnings.Add($"{seriesId} observation {index}: no observation date; row skipped.");
                index++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(value) || value == ".")
            {
                warnings.Add($"{seriesId} {date:yyyy-MM-dd}: no observation published ('.'); row skipped.");
                index++;
                continue;
            }

            events.Add(new IndustryEvent
            {
                EventDate = date.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                EventType = "Macroeconomic",
                Title = ProviderValues.Truncate($"{seriesId} · {date:yyyy-MM-dd}", 256),
                Summary = ProviderValues.Truncate($"{seriesId} observed {value}.", 512),
                ImpactClassification = "Unclassified",
            });

            index++;
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = seriesId,
            IndustryEvents = events,
            Warnings = warnings,
        };
    }

    private static JsonDocument Parse(ProviderResponse response)
    {
        if (response.Format != ProviderPayloadFormat.Json)
        {
            throw new ProviderPayloadException(
                $"FRED payload for dataset '{response.Dataset}' is '{response.Format}', not JSON.");
        }

        try
        {
            return JsonDocument.Parse(response.Payload);
        }
        catch (JsonException exception)
        {
            throw new ProviderPayloadException(
                $"FRED payload for dataset '{response.Dataset}' is not valid JSON: {exception.Message}",
                exception);
        }
    }
}

/// <summary>
/// Reads an RSS 2.0 or Atom news feed into canonical news intelligence plus a searchable document per
/// item. XML is parsed with <see cref="System.Xml.Linq"/> under DTD-prohibited settings, so a hostile feed
/// cannot expand entities or reach the network.
/// </summary>
public sealed class RssPayloadReader : IProviderPayloadReader
{
    /// <summary>Provider identifier this reader serves.</summary>
    public const string ProviderId = "news-rss";

    /// <inheritdoc />
    public bool CanRead(string providerId, DataCategory category) =>
        string.Equals(providerId, ProviderId, StringComparison.OrdinalIgnoreCase) &&
        category == DataCategory.News;

    /// <inheritdoc />
    public NormalizationOutcome Read(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (response.Dataset != ProviderDatasets.RssFeed)
        {
            throw new ProviderPayloadException(
                $"RSS dataset '{response.Dataset}' has no reader. Known datasets: '{ProviderDatasets.RssFeed}'.");
        }

        var document = ParseXml(response);
        var root = document.Root ?? throw new ProviderPayloadException("RSS payload has no root element.");

        var channel = root.Elements().FirstOrDefault(element => LocalName(element) == "channel");
        var entries = channel is not null
            ? channel.Elements().Where(element => LocalName(element) == "item").ToArray()
            : root.Elements().Where(element => LocalName(element) == "entry").ToArray();

        var feedTitle = channel is not null
            ? ChildValue(channel, "title")
            : ChildValue(root, "title");

        var news = new List<NewsItem>();
        var documents = new List<KnowledgeSearchDocument>();
        var warnings = new List<string>();
        var index = 0;

        foreach (var entry in entries)
        {
            var headline = entry.Elements().FirstOrDefault(element => LocalName(element) == "title") is { } titleElement
                ? ProviderValues.StripMarkup(titleElement.Value)
                : string.Empty;

            var published = ChildValue(entry, "pubDate") ?? ChildValue(entry, "published") ?? ChildValue(entry, "updated");
            var summary = ChildValue(entry, "description") ?? ChildValue(entry, "summary") ?? ChildValue(entry, "content");
            var link = ChildValue(entry, "link") ?? entry.Elements()
                .FirstOrDefault(element => LocalName(element) == "link")
                ?.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName == "href")?.Value;

            var publishedAt = ParseInstant(published);

            if (string.IsNullOrWhiteSpace(headline) || publishedAt is null)
            {
                warnings.Add($"Feed item {index}: missing title or publication date; item skipped.");
                index++;
                continue;
            }

            var body = ProviderValues.StripMarkup(summary);
            var source = ProviderValues.Truncate(feedTitle ?? ProviderId, 256);

            news.Add(new NewsItem
            {
                PublishedDate = publishedAt.Value.UtcDateTime,
                Source = source,
                Headline = ProviderValues.Truncate(headline, 256),
                Summary = ProviderValues.Truncate(body, 4000),
                Sentiment = "Unclassified",
                Category = "News",
            });

            documents.Add(new KnowledgeSearchDocument
            {
                Id = DeterministicGuid.Create($"{ProviderId}|{link ?? headline}|{publishedAt.Value.UtcDateTime:O}"),
                SourceType = SearchSourceType.News,
                Title = ProviderValues.Truncate(headline, 256),
                Body = string.IsNullOrWhiteSpace(body) ? headline : body,
                Provider = ProviderId,
                SourceUri = link,
                PublishedAt = publishedAt.Value.UtcDateTime,
                MetadataJson = JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    ["feed"] = source,
                    ["sentiment"] = "Unclassified",
                }),
            });

            index++;
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            News = news,
            SearchDocuments = documents,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"news-feed-{response.Provenance.RetrievedAt.UtcDateTime:yyyyMMddHHmmss}.xml",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static System.Xml.Linq.XDocument ParseXml(ProviderResponse response)
    {
        if (response.Format is not (ProviderPayloadFormat.Xml or ProviderPayloadFormat.Text))
        {
            throw new ProviderPayloadException(
                $"RSS payload for dataset '{response.Dataset}' is '{response.Format}', not XML.");
        }

        var settings = new System.Xml.XmlReaderSettings
        {
            DtdProcessing = System.Xml.DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreWhitespace = true,
        };

        try
        {
            using var reader = System.Xml.XmlReader.Create(new StringReader(response.Payload), settings);
            return System.Xml.Linq.XDocument.Load(reader);
        }
        catch (System.Xml.XmlException exception)
        {
            throw new ProviderPayloadException(
                $"RSS payload for dataset '{response.Dataset}' is not valid XML: {exception.Message}",
                exception);
        }
    }

    private static string LocalName(System.Xml.Linq.XElement element) => element.Name.LocalName;

    private static string? ChildValue(System.Xml.Linq.XElement element, string localName)
    {
        var child = element.Elements().FirstOrDefault(candidate => LocalName(candidate) == localName);

        if (child is null || string.IsNullOrWhiteSpace(child.Value))
        {
            return null;
        }

        return ProviderValues.StripMarkup(child.Value);
    }

    private static DateTimeOffset? ParseInstant(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instant)
            ? instant
            : null;
}
