using System.Net;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the purge path (<c>WAVE-3.37</c>, <c>WI-0196</c>, <c>DEC-153</c>): the client sends the typed ticker as the confirmation to the
/// right route, and the page offers the act only to a principal holding <c>Administration.Manage</c> — never to a portfolio manager,
/// who sees archive instead.
/// </summary>
public sealed class OpportunityPurgeTests
{
    private const string PurgeJson = """
        {
          "outcome": "Purged",
          "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
          "symbol": "PIQX",
          "confirmation": "PIQX",
          "documentsDeleted": 12,
          "catalogArtifactsPurged": 3,
          "memoryRecordsDeleted": 2
        }
        """;

    [Fact]
    public async Task TheClientSendsTheTypedTickerAsTheConfirmation()
    {
        var handler = new RecordingHandler(PurgeJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Administrator", ["Administration.Manage"]);

        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            new PiqDiagnostics());

        var result = await client.PurgeOpportunityAsync(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"), "PIQX");

        Assert.True(result.IsSuccess);
        Assert.Equal("Purged", result.Value!.Outcome);
        Assert.Equal(12, result.Value.DocumentsDeleted);
        Assert.Equal(2, result.Value.MemoryRecordsDeleted);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal("/api/opportunities/0f8fad5b-d9cb-469f-a165-70867728950e?confirm=PIQX", request.RequestUri!.PathAndQuery);
        Assert.Null(request.Content);
    }

    [Fact]
    public async Task AnUnsignedClientCannotPurgeATicker()
    {
        var handler = new RecordingHandler(PurgeJson);
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            new PiqCredentials(),
            new PiqDiagnostics());

        var result = await client.PurgeOpportunityAsync(Guid.NewGuid(), "PIQX");

        Assert.False(result.IsSuccess);
        Assert.Contains("Not signed in", result.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public void ThePageOffersThePurgeOnlyToAnAdministratorAndRequiresTheTicker()
    {
        Assert.Contains("data-action=\"purge-panel\"", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"purge-toggle\"", Page, StringComparison.Ordinal);
        Assert.Contains("CanPurge && purgeOpen", Page, StringComparison.Ordinal);
        Assert.Contains("data-action=\"purge-ticker\"", Page, StringComparison.Ordinal);
        Assert.Contains("Session.Credentials.Can(PiqClientCapabilities.AdministrationManage)", Page, StringComparison.Ordinal);
        Assert.Contains("PurgeConfirmed", Page, StringComparison.Ordinal);
        Assert.Contains("aria-expanded=\"@purgeOpen\"", Page, StringComparison.Ordinal);
        Assert.Contains("It cannot be undone", Page, StringComparison.Ordinal);
        Assert.Contains("PurgeOpportunityAsync(OpportunityId, purgeConfirmation)", Page, StringComparison.Ordinal);
    }

    private static string Page => File.ReadAllText(
        Path.Combine(RepositoryRoot(), "src", "PIQ.Client.Wasm", "Pages", "OpportunityDetail.razor"));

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
        public int Calls { get; private set; }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastRequest = request;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
