using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// RSS/Atom news connector over the configured public feeds. Feeds are collected one document at a time so
/// each payload keeps its own provenance and raw artifact; the feed name selects which one (PIQ 07 §2,
/// WI-0016).
/// </summary>
public sealed class NewsRssConnector : ConnectorProviderBase, INewsProvider
{
    /// <summary>Provider identifier recorded in provenance.</summary>
    public const string ProviderId = "news-rss";

    /// <inheritdoc />
    public override ProviderCapabilityProfile Profile { get; } = new()
    {
        ProviderId = ProviderId,
        DisplayName = "Financial news feeds (RSS/Atom)",
        Categories = [DataCategory.News],
        Mode = ProviderMode.Passive,
        Capabilities = ProviderCapability.EventDriven | ProviderCapability.Backfill,
        Freshness = ProviderFreshness.Realtime,
        Feed = "rss-atom",
        TermsVersion = "public-feed-terms-2026-11",
        Quota = ProviderQuota.Unlimited,
        Entitlement = ProviderEntitlement.Free,
        Datasets = [ProviderDatasets.RssFeed],
    };

    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    public NewsRssConnector(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
        : base(options, httpClient, timeProvider)
    {
    }

    /// <inheritdoc />
    public override bool IsConfigured => Options.NewsFeeds.Any(feed => !string.IsNullOrWhiteSpace(feed.Url));

    /// <summary>Feeds this connector can collect, in configuration order.</summary>
    public IReadOnlyList<ConnectorOptions.NewsFeedOptions> ConfiguredFeeds =>
        Options.NewsFeeds.Where(feed => !string.IsNullOrWhiteSpace(feed.Url)).ToArray();

    /// <inheritdoc />
    public IReadOnlyList<string> Feeds =>
        ConfiguredFeeds.Select(feed => feed.Name).ToArray();

    /// <inheritdoc />
    public async Task<ProviderResponse> GetNewsAsync(
        NewsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "The RSS news connector is not configured: 'PIQ:Connectors:News:Feeds' is empty. Add at least " +
                "one feed (name + url) to configuration, or disable the connector.");
        }

        var feed = ResolveFeed(request.Feed);

        var call = await HttpClient.GetAsync(Profile, feed.Url, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var response = CreateResponse(
            call,
            DataCategory.News,
            ProviderPayloadFormat.Xml,
            ProviderDatasets.RssFeed,
            feed.Name);

        return response with
        {
            Provenance = response.Provenance with { Feed = $"rss:{feed.Name}" },
        };
    }

    private ConnectorOptions.NewsFeedOptions ResolveFeed(string? requestedFeed)
    {
        var feeds = ConfiguredFeeds;

        if (string.IsNullOrWhiteSpace(requestedFeed))
        {
            return feeds[0];
        }

        return feeds.FirstOrDefault(feed =>
                   string.Equals(feed.Name, requestedFeed, StringComparison.OrdinalIgnoreCase))
               ?? throw new ArgumentException(
                   $"Feed '{requestedFeed}' is not configured. Known feeds: " +
                   $"{string.Join(", ", feeds.Select(feed => feed.Name))}.",
                   nameof(requestedFeed));
    }
}
