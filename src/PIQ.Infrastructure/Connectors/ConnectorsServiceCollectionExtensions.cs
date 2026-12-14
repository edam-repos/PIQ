using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Composition root for the provider-agnostic ingestion layer: the free-tier connectors, the capability
/// router and the canonical normalizer. Every connector is registered against its abstraction and against
/// <see cref="IConnectorProvider"/>, so the router sees it without any consumer referencing the type.
/// </summary>
public static class ConnectorsServiceCollectionExtensions
{
    /// <summary>
    /// Registers the connectors, the request gate, the transport, the capability router and the payload
    /// readers of the canonical normalizer.
    /// </summary>
    /// <param name="services">Service collection to extend.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddPiqConnectors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // Options are built when the layer is first resolved, not at registration (DEC-011), so test hosts
        // can substitute configuration after the container is composed.
        services.AddSingleton(serviceProvider =>
            BuildOptions(serviceProvider.GetRequiredService<IConfiguration>()));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ProviderRequestGate>();

        // Every connector is registered against IConnectorProvider with AddSingleton, not TryAdd: TryAdd keeps only the
        // first registration of a service type, so the router would see one connector and every other provider would be
        // invisible to Resolve/ResolveAll (the defect the data-source read found, WI-0209).
        // One client for every provider: per-call timeouts are applied with a linked token, and the quota
        // gate — not the socket lifetime — is what throttles requests.
        // Decompression is on: the SEC answers gzip, and a handler that hands the bytes through as text produced
        // "'0x1F' is an invalid start of a value" on the first configured refresh (WI-0207).
        services.TryAddSingleton(_ => new HttpClient(new System.Net.Http.SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            CookieContainer = new System.Net.CookieContainer(),
            UseCookies = true,
        })
        {
            Timeout = Timeout.InfiniteTimeSpan,
        });
        services.TryAddSingleton<IProviderHttpClient, ProviderHttpClient>();

        services.TryAddSingleton<YahooConnector>();
        services.TryAddSingleton<IMarketDataProvider>(provider => provider.GetRequiredService<YahooConnector>());
        services.TryAddSingleton<IOptionChainProvider>(provider => provider.GetRequiredService<YahooConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<YahooConnector>());

        services.TryAddSingleton<FinnhubMarketDataConnector>();
        services.TryAddSingleton<IMarketDataProvider>(provider => provider.GetRequiredService<FinnhubMarketDataConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<FinnhubMarketDataConnector>());

        services.TryAddSingleton<FinnhubNewsConnector>();
        services.TryAddSingleton<INewsProvider>(provider => provider.GetRequiredService<FinnhubNewsConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<FinnhubNewsConnector>());

        services.TryAddSingleton<SecEdgarConnector>();
        services.TryAddSingleton<IFinancialDataProvider>(provider => provider.GetRequiredService<SecEdgarConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<SecEdgarConnector>());

        services.TryAddSingleton<FredConnector>();
        services.TryAddSingleton<IMacroDataProvider>(provider => provider.GetRequiredService<FredConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<FredConnector>());

        services.TryAddSingleton<NewsRssConnector>();
        services.TryAddSingleton<INewsProvider>(provider => provider.GetRequiredService<NewsRssConnector>());
        services.AddSingleton<IConnectorProvider>(provider => provider.GetRequiredService<NewsRssConnector>());

        services.TryAddSingleton<IConnectorProviderRegistry, ConnectorProviderRegistry>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IProviderPayloadReader, YahooPayloadReader>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IProviderPayloadReader, FinnhubPayloadReader>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IProviderPayloadReader, SecEdgarPayloadReader>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IProviderPayloadReader, FredPayloadReader>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IProviderPayloadReader, RssPayloadReader>());

        services.TryAddSingleton<ICanonicalDataNormalizer, CanonicalDataNormalizer>();

        // The single write path from a payload to the three sinks (PIQ 07 §5). Scoped, because it writes
        // through the request's unit of work rather than holding a DbContext for the process lifetime.
        services.TryAddScoped<ICanonicalIngestionService, CanonicalIngestionService>();

        return services;
    }

    private static ConnectorOptions BuildOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(ConnectorOptions.SectionName);
        var defaults = new ConnectorOptions();

        var feeds = section.GetSection("News:Feeds")
            .GetChildren()
            .Select(child => new ConnectorOptions.NewsFeedOptions
            {
                Name = child["Name"] ?? child["Url"] ?? string.Empty,
                Url = child["Url"] ?? string.Empty,
            })
            .Where(feed => !string.IsNullOrWhiteSpace(feed.Url))
            .ToArray();

        var series = section.GetSection("Macro:Series")
            .GetChildren()
            .Select(child => child.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .ToArray();

        if (series.Length == 0)
        {
            series = section.GetSection("Fred:Series")
                .GetChildren()
                .Select(child => child.Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!)
                .ToArray();
        }

        return new ConnectorOptions
        {
            RequestTimeoutSeconds = section.GetValue("RequestTimeoutSeconds", defaults.RequestTimeoutSeconds),
            RetryAttempts = section.GetValue("RetryAttempts", defaults.RetryAttempts),
            UserAgent = section["UserAgent"] ?? defaults.UserAgent,
            YahooBaseUrl = section["Yahoo:BaseUrl"] ?? defaults.YahooBaseUrl,
            FinnhubBaseUrl = section["Finnhub:BaseUrl"] ?? defaults.FinnhubBaseUrl,
            FinnhubApiKey = configuration["ApiKeys:Finnhub"] ?? section["Finnhub:ApiKey"] ?? string.Empty,
            SecBaseUrl = section["Sec:BaseUrl"] ?? defaults.SecBaseUrl,
            SecArchiveBaseUrl = section["Sec:ArchiveBaseUrl"] ?? defaults.SecArchiveBaseUrl,
            SecUserAgent = section["Sec:UserAgent"] ?? string.Empty,
            FredBaseUrl = section["Fred:BaseUrl"] ?? defaults.FredBaseUrl,
            FredApiKey = configuration["ApiKeys:Fred"] ?? section["Fred:ApiKey"] ?? string.Empty,
            MacroSeries = series.Length == 0 ? defaults.MacroSeries : series,
            NewsFeeds = feeds,
        };
    }
}
