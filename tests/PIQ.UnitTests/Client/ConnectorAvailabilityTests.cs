using System.Net;
using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the data-source read (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): the client asks one route, binds each source with its
/// configured flag, and the settings dialog shows them so a missing source is visible as a missing source rather than as a
/// broken feature.
/// </summary>
public sealed class PiqDataSourceTests
{
    private const string SourcesJson = """
        [
          {
            "providerId": "yahoo",
            "displayName": "Yahoo Finance",
            "categories": ["MarketData"],
            "isConfigured": true,
            "feed": "chart-v8-eod"
          },
          {
            "providerId": "sec-edgar",
            "displayName": "SEC EDGAR",
            "categories": ["FinancialStatements"],
            "isConfigured": false,
            "feed": "companyfacts-v1"
          }
        ]
        """;

    [Fact]
    public void ASourceIsReadWithItsCategoriesAndItsConfiguredFlag()
    {
        var sources = JsonSerializer.Deserialize<IReadOnlyList<PiqDataSource>>(
            SourcesJson,
            PiqClientJson.Options);

        Assert.NotNull(sources);
        Assert.Equal(2, sources!.Count);
        Assert.Equal("yahoo", sources[0].ProviderId);
        Assert.True(sources[0].IsConfigured);
        Assert.True(sources[1].IsConfigured == false);
        Assert.False(sources[1].IsConfigured);
        Assert.Contains("FinancialStatements", sources[1].Categories);
    }

    [Fact]
    public async Task TheClientReadsTheDataSourcesFromTheOneRoute()
    {
        var handler = new RecordingHandler(SourcesJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", ["Opportunity.Read"]);

        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            new PiqDiagnostics());

        var result = await client.GetPiqDataSourceAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Equal("/api/connectors", handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public void TheSettingsDialogNamesEachSourceAndSaysWhichIsNotConfigured()
    {
        Assert.Contains("piq-data-sources", Settings, StringComparison.Ordinal);
        Assert.Contains("data-provider=", Settings, StringComparison.Ordinal);
        Assert.Contains("data-configured=", Settings, StringComparison.Ordinal);
        Assert.Contains("Not configured", Settings, StringComparison.Ordinal);
        Assert.Contains("SEC_USER_AGENT", Settings, StringComparison.Ordinal);
        Assert.Contains("This list names no credential.", Settings, StringComparison.Ordinal);
    }

    private static string Settings => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Shared", "PiqSettingsDialog.razor"));

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PIQ.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    private sealed class RecordingHandler(string payload) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
