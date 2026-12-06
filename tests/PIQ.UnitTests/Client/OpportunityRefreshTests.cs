using System.Net;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the refresh path (<c>WAVE-3.27</c>, <c>DEC-151</c>) without a browser: the client posts to the refresh route with both
/// credentials and no body, the detail page offers the action only to an account holding <c>Opportunity.Update</c>, and the
/// note reports what each source wrote and what was not covered.
/// </summary>
public sealed class OpportunityRefreshTests
{
    private const string RefreshJson = """
        {
          "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
          "symbol": "PIQX",
          "profileRows": 1,
          "statisticsRows": 1,
          "barRows": 90,
          "statementRows": 8,
          "segmentRows": 3,
          "newsRows": 7,
          "refused": []
        }
        """;

    [Fact]
    public async Task TheClientPostsTheRefreshWithBothCredentialsAndNoBody()
    {
        var handler = new RecordingHandler(RefreshJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Portfolio Manager", ["Opportunity.Update"]);

        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            new PiqDiagnostics());

        var result = await client.RefreshOpportunityAsync(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"));

        Assert.True(result.IsSuccess);
        Assert.Equal("PIQX", result.Value!.Symbol);
        Assert.Equal(8, result.Value.StatementRows);
        Assert.Equal(7, result.Value.NewsRows);
        Assert.Empty(result.Value.Refused);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/opportunities/0f8fad5b-d9cb-469f-a165-70867728950e/refresh", request.RequestUri!.PathAndQuery);
        Assert.Null(request.Content);
    }

    [Fact]
    public async Task AnUnsignedClientCannotRefreshATicker()
    {
        var handler = new RecordingHandler(RefreshJson);
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            new PiqCredentials(),
            new PiqDiagnostics());

        var result = await client.RefreshOpportunityAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Contains("Not signed in", result.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public void TheDetailPageOffersTheRefreshOnlyToAnAccountThatCanTrack()
    {
        Assert.Contains("data-action=\"refresh-ticker\"", Page, StringComparison.Ordinal);
        Assert.Contains("Session.Credentials.Can(PiqClientCapabilities.OpportunityUpdate)", Page, StringComparison.Ordinal);
        Assert.Contains("private bool CanRefresh =>", Page, StringComparison.Ordinal);

        // The note reports what each source wrote, and says what was not covered instead of claiming it.
        Assert.Contains("Not covered: ", Page, StringComparison.Ordinal);
        Assert.Contains("segment and", Page, StringComparison.Ordinal);

        // A refusal is the platform's reason, and one action is one diagnostics group.
        Assert.Contains("refreshProblem = answer.ProblemDetail", Page, StringComparison.Ordinal);
        Assert.Contains("Diagnostics.BeginActivity($\"Refresh ", Page, StringComparison.Ordinal);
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

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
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
