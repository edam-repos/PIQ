using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// A transport that answers from a queue instead of the network. Connectors are tested against payloads,
/// not against providers: the point of the abstraction is that a test never needs the vendor (PIQ 07 §5).
/// </summary>
internal sealed class StubProviderHttpClient : IProviderHttpClient
{
    private readonly Queue<Func<string, ProviderCallResult>> _responders = new();
    private readonly List<string> _requestedUris = [];
    private readonly List<IReadOnlyDictionary<string, string>?> _requestedHeaders = [];

    /// <summary>URIs requested, in order.</summary>
    public IReadOnlyList<string> RequestedUris => _requestedUris;

    /// <summary>Headers supplied on each request, in order.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string>?> RequestedHeaders => _requestedHeaders;

    /// <summary>Queues a successful response body.</summary>
    /// <param name="payload">Body text to return.</param>
    /// <returns>The same stub, for chaining.</returns>
    public StubProviderHttpClient Enqueue(string payload)
    {
        _responders.Enqueue(uri => new ProviderCallResult(uri, payload, FixedTimeProvider.Instant));

        return this;
    }

    /// <summary>Queues a transport failure.</summary>
    /// <param name="exception">Exception to raise.</param>
    /// <returns>The same stub, for chaining.</returns>
    public StubProviderHttpClient Throw(Exception exception)
    {
        _responders.Enqueue(_ => throw exception);

        return this;
    }

    /// <inheritdoc />
    public Task<ProviderCallResult> GetAsync(
        ProviderCapabilityProfile profile,
        string uri,
        IReadOnlyDictionary<string, string>? additionalHeaders = null,
        CancellationToken cancellationToken = default)
    {
        _requestedUris.Add(uri);
        _requestedHeaders.Add(additionalHeaders);

        if (!_responders.TryDequeue(out var responder))
        {
            throw new InvalidOperationException(
                $"Unexpected provider call to '{uri}': the test queued no response for it.");
        }

        return Task.FromResult(responder(uri));
    }
}

/// <summary>A clock that never moves, so provenance and fingerprints are deterministic.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    /// <summary>The instant every test observes.</summary>
    public static readonly DateTimeOffset Instant = new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly DateTimeOffset _now;

    /// <summary>Creates the clock.</summary>
    /// <param name="now">Instant to report; defaults to <see cref="Instant"/>.</param>
    public FixedTimeProvider(DateTimeOffset? now = null) => _now = now ?? Instant;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>Connector configuration with test-friendly URLs and optional credentials.</summary>
internal static class TestConnectorOptions
{
    /// <summary>Builds options.</summary>
    /// <param name="finnhubKey">Finnhub key, or null to leave the connector unconfigured.</param>
    /// <param name="fredKey">FRED key, or null to leave the connector unconfigured.</param>
    /// <param name="secUserAgent">SEC contact agent, or null to leave the connector unconfigured.</param>
    /// <param name="feeds">RSS feeds to configure.</param>
    /// <returns>The options instance.</returns>
    public static ConnectorOptions Create(
        string? finnhubKey = "test-finnhub-key",
        string? fredKey = "test-fred-key",
        string? secUserAgent = "PIQ.Tests contact@example.com",
        params (string Name, string Url)[] feeds)
    {
        var feedOptions = new List<ConnectorOptions.NewsFeedOptions>();

        foreach (var (name, url) in feeds)
        {
            feedOptions.Add(new ConnectorOptions.NewsFeedOptions { Name = name, Url = url });
        }

        return new ConnectorOptions
        {
            RequestTimeoutSeconds = 5,
            RetryAttempts = 0,
            UserAgent = "PIQ.Tests/1.0",
            YahooBaseUrl = "https://yahoo.test",
            FinnhubBaseUrl = "https://finnhub.test",
            FinnhubApiKey = finnhubKey ?? string.Empty,
            SecBaseUrl = "https://sec.test",
            SecArchiveBaseUrl = "https://sec.test",
            SecUserAgent = secUserAgent ?? string.Empty,
            FredBaseUrl = "https://fred.test",
            FredApiKey = fredKey ?? string.Empty,
            MacroSeries = ["DFF"],
            NewsFeeds = feedOptions,
        };
    }
}

/// <summary>A market-data connector whose profile and configuration state the test decides.</summary>
internal sealed class StubMarketDataProvider : IMarketDataProvider
{
    /// <summary>Creates the stub.</summary>
    /// <param name="profile">Profile to publish.</param>
    /// <param name="isConfigured">Whether the stub claims to be configured.</param>
    public StubMarketDataProvider(ProviderCapabilityProfile profile, bool isConfigured = true)
    {
        Profile = profile;
        IsConfigured = isConfigured;
    }

    /// <inheritdoc />
    public ProviderCapabilityProfile Profile { get; }

    /// <inheritdoc />
    public bool IsConfigured { get; }

    /// <inheritdoc />
    public Task<ProviderResponse> GetDailyBarsAsync(TradeBarRequest request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The routing test does not fetch bars.");

    /// <inheritdoc />
    public Task<ProviderResponse> GetMarketStatisticsAsync(SecurityLookup lookup, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The routing test does not fetch quotes.");

    /// <inheritdoc />
    public Task<ProviderResponse> GetSecurityIdentityAsync(SecurityLookup lookup, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The routing test does not resolve identities.");
}

/// <summary>Builds capability profiles for routing tests.</summary>
internal static class TestProfiles
{
    /// <summary>Creates a market-data profile.</summary>
    /// <param name="providerId">Provider identifier.</param>
    /// <param name="capabilities">Declared capabilities.</param>
    /// <param name="datasets">Declared datasets.</param>
    /// <param name="feed">Provenance feed identifier.</param>
    /// <returns>The profile.</returns>
    public static ProviderCapabilityProfile MarketData(
        string providerId,
        ProviderCapability capabilities,
        IReadOnlyList<string> datasets,
        string feed = "test-feed") =>
        new()
        {
            ProviderId = providerId,
            DisplayName = providerId,
            Categories = [DataCategory.MarketData],
            Mode = ProviderMode.Active,
            Capabilities = capabilities,
            Freshness = ProviderFreshness.Delayed15Minutes,
            Feed = feed,
            TermsVersion = "test-terms",
            Datasets = datasets,
        };
}

/// <summary>Builds provenance for reader tests that start from a payload rather than a connector.</summary>
internal static class TestProvenance
{
    /// <summary>Creates provenance for a provider.</summary>
    /// <param name="providerId">Provider identifier.</param>
    /// <param name="feed">Feed identifier; defaults to the provider id.</param>
    /// <returns>The provenance record.</returns>
    public static ProviderProvenance Create(string providerId, string? feed = null) =>
        new(providerId, feed ?? providerId, "test-terms", FixedTimeProvider.Instant);
}
