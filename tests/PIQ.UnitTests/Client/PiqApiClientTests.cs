using System.Net;
using System.Text;
using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the client's path to the platform without a browser or a server: the credentials it sends, the absence it
/// reports when nobody signed in, and the refusal it reports when the platform says <c>401</c>. The route and the
/// response shape are the API's own, so a drift here is a build or a test failure rather than a blank page.
/// </summary>
public sealed class PiqApiClientTests
{
    private const string PageJson = """
        { "items": [], "totalCount": 0, "skip": 0, "take": 50 }
        """;

    [Fact]
    public async Task AnUnsignedClientAsksForNothingAndSaysWhy()
    {
        var handler = new RecordingHandler(PageJson);
        var credentials = new PiqCredentials();
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var result = await client.GetOpportunitiesAsync();

        Assert.False(result.IsSuccess);
        Assert.Contains("Not signed in", result.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task ASignedInClientSendsBothCredentialsToTheOpportunityRoute()
    {
        var handler = new RecordingHandler(PageJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var result = await client.GetOpportunitiesAsync(0, 25);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(0, result.Value!.TotalCount);
        Assert.Equal(1, handler.Calls);

        var request = handler.LastRequest;
        Assert.NotNull(request);
        Assert.Equal("/api/opportunities?skip=0&take=25", request!.RequestUri!.PathAndQuery);
        Assert.Equal("app-token", request.Headers.GetValues(PiqClientHeaders.ApplicationToken).Single());
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal("bearer-token", request.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task ThePickerSearchTravelsInTheQueryAndIsEncoded()
    {
        var handler = new RecordingHandler(PageJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var result = await client.GetOpportunitiesAsync(0, 20, search: "  Contoso Widgets  ");

        Assert.True(result.IsSuccess);

        // WAVE-4.16-Refinement (WI-0285): the picker's term is trimmed and encoded, so a company name with a space arrives
        // as one query value rather than three.
        Assert.Equal(
            "/api/opportunities?skip=0&take=20&search=Contoso%20Widgets",
            handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task ARefusedTokenIsReportedAsARefusalRatherThanAnEmptyPage()
    {
        var handler = new RecordingHandler("{}", HttpStatusCode.Unauthorized);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "expired", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var result = await client.GetOpportunitiesAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(401, result.StatusCode);
        Assert.Contains("Sign in again", result.ProblemDetail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AProblemBodyIsShownWithItsOwnReason()
    {
        const string problem = """
            { "title": "Opportunity not found", "detail": "No canonical opportunity 'x' is recorded.", "status": 404 }
            """;

        var handler = new RecordingHandler(problem, HttpStatusCode.NotFound);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var result = await client.GetOpportunityAsync(Guid.NewGuid());

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.Equal("Opportunity not found: No canonical opportunity 'x' is recorded.", result.ProblemDetail);
    }

    [Fact]
    public async Task SignInPostsTypedCredentialsAndRemembersTheTokenInMemory()
    {
        const string token = """
            {
              "accessToken": "issued-token",
              "tokenType": "Bearer",
              "expiresIn": 3600,
              "principalId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "name": "Development Analyst",
              "principalType": "User",
              "tenantId": "piq-local",
              "subscription": "Developer",
              "agentRole": null,
              "capabilities": [ "Opportunity.Read", "Thesis.Read" ]
            }
            """;

        var handler = new RecordingHandler(token);
        var credentials = new PiqCredentials();
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var signedIn = await client.SignInAsync("app-token", "analyst", "secret");

        Assert.True(signedIn.IsSuccess);
        Assert.Equal("Development Analyst", signedIn.Value!.Name);
        Assert.Equal("issued-token", credentials.AccessToken);
        Assert.True(credentials.IsSignedIn);
        Assert.True(credentials.Can("Opportunity.Read"));
        Assert.False(credentials.Can("Thesis.Modify"));

        var request = handler.LastRequest;
        Assert.NotNull(request);
        Assert.Equal("/api/security/development-token", request!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, request.Method);

        // The application token is a request header, never a query-string secret a proxy could log.
        Assert.Equal("app-token", request.Headers.GetValues(PiqClientHeaders.ApplicationToken).Single());
        Assert.DoesNotContain("app-token", request.RequestUri.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SignInWithoutAnApplicationTokenDoesNotCallThePlatform()
    {
        var handler = new RecordingHandler("{}");
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            new PiqCredentials(),
            new PiqDiagnostics());

        var signedIn = await client.SignInAsync(string.Empty, "analyst", "secret");

        Assert.False(signedIn.IsSuccess);
        Assert.Contains("application token", signedIn.ProblemDetail, StringComparison.Ordinal);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task TheBarRouteIsTheOneTheQuotePanelReadsAndItCarriesBothCredentials()
    {
        const string series = """
            { "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "totalRecordedBars": 0,
              "bars": [], "note": "No daily bar is recorded for this opportunity." }
            """;

        var handler = new RecordingHandler(series);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var opportunityId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
        var result = await client.GetBarsAsync(opportunityId, take: 120);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Bars);
        Assert.NotNull(result.Value.Note);

        var request = handler.LastRequest;
        Assert.NotNull(request);
        Assert.Equal(
            $"/api/opportunities/{opportunityId}/bars?take=120",
            request!.RequestUri!.PathAndQuery);
        Assert.Equal("app-token", request.Headers.GetValues(PiqClientHeaders.ApplicationToken).Single());
        Assert.Equal("bearer-token", request.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task TheNotificationReadIsScopedToTheOpportunityItNames()
    {
        var handler = new RecordingHandler("[]");
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var opportunityId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");
        await client.GetNotificationsAsync(opportunityId, take: 10);

        var request = handler.LastRequest;
        Assert.NotNull(request);
        Assert.Equal(
            $"/api/notifications?opportunityId={opportunityId}&take=10&unreadOnly=false",
            request!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task TheDashboardRoutesAreTheOnesTheApiMaps()
    {
        var handler = new RecordingHandler("[]");
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var opportunityId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");

        await client.GetEventMetadataAsync(opportunityId, take: 25, eventType: "CorporateEvent");
        Assert.Equal(
            $"/api/events/metadata?opportunityId={opportunityId}&take=25&eventType=CorporateEvent",
            handler.LastRequest!.RequestUri!.PathAndQuery);

        await client.GetRecalibrationsAsync(opportunityId, take: 12);
        Assert.Equal(
            $"/api/opportunities/{opportunityId}/recalibrations?take=12",
            handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task TheMemorySearchRouteIsTheOneTheMemoryWorkbenchReadsAndItBindsEveryParameter()
    {
        const string search = """
            { "query": "covered call", "results": [], "note": "Nothing in the memory matches." }
            """;

        var handler = new RecordingHandler(search);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var opportunityId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");
        var result = await client.SearchMemoryAsync("covered call", take: 10, opportunityId: opportunityId, kind: MemoryRecordKind.Lesson);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Results);
        Assert.NotNull(result.Value.Note);

        Assert.Equal(
            $"/api/memory/search?q=covered%20call&take=10&opportunityId={opportunityId}&kind=Lesson",
            handler.LastRequest!.RequestUri!.PathAndQuery);
        Assert.Equal("bearer-token", handler.LastRequest.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task AMemorySearchWithoutAScopeAsksTheWholeMemoryAndSaysNothingItWasNotAskedTo()
    {
        var handler = new RecordingHandler("""{ "query": "q", "results": [], "note": null }""");
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        await client.SearchMemoryAsync("q");

        Assert.Equal("/api/memory/search?q=q&take=20", handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task TheMemoryRecordReadIsTheOneTheMemoryWorkbenchReads()
    {
        const string record = """
            {
              "memoryRecordId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
              "kind": "Lesson",
              "opportunityId": null,
              "symbol": "PIQX",
              "title": "A lesson",
              "author": "Development Analyst",
              "occurredAt": "2026-11-10T00:00:00Z",
              "recordedAt": "2026-11-11T00:00:00Z",
              "evidenceFingerprints": [ "FINGERPRINT-1" ]
            }
            """;

        var handler = new RecordingHandler(record);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") }, credentials, new PiqDiagnostics());

        var memoryRecordId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");
        var result = await client.GetMemoryRecordAsync(memoryRecordId);

        Assert.True(result.IsSuccess);
        Assert.Equal(MemoryRecordKind.Lesson, result.Value!.Kind);
        Assert.Equal("PIQX", result.Value.Symbol);
        Assert.Equal(new[] { "FINGERPRINT-1" }, result.Value.EvidenceFingerprints);
        Assert.Null(result.Value.OpportunityId);

        Assert.Equal($"/api/memory/records/{memoryRecordId}", handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task ASuccessfulCallAtWorkflowRecordsExactlyOneInformationEntry()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var handler = new RecordingHandler(PageJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            diagnostics);

        var result = await client.GetOpportunitiesAsync(0, 25);

        Assert.True(result.IsSuccess);
        Assert.Single(diagnostics.Entries);

        var entry = diagnostics.Entries[0];
        Assert.Equal(PiqDiagnosticSeverity.Info, entry.Severity);

        // WAVE-3.23 (DEC-149): the first line carries the outcome and the elapsed time; the whole request line — method,
        // path and query — is its own field, so the panel renders it on the row below.
        Assert.Contains("200", entry.Message, StringComparison.Ordinal);
        Assert.Contains(" ms", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("/api/", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("GET", entry.Message, StringComparison.Ordinal);
        Assert.Equal("GET /api/opportunities?skip=0&take=25", entry.Request);

        // The panel's counts measure issues, not volume: a traced call opens nothing and reddens nothing.
        Assert.Equal(0, diagnostics.ErrorCount);
        Assert.Equal(0, diagnostics.WarningCount);
        Assert.False(diagnostics.HasIssues);
    }

    [Fact]
    public async Task TheQuietDefaultRecordsNothingForASuccessfulCall()
    {
        var diagnostics = new PiqDiagnostics();
        var handler = new RecordingHandler(PageJson);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            diagnostics);

        var result = await client.GetOpportunitiesAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(diagnostics.Entries);
        Assert.False(diagnostics.HasIssues);
    }

    [Fact]
    public async Task AFailedCallIsStillOneEntryAndItCarriesItsElapsedTime()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var handler = new RecordingHandler("{}", HttpStatusCode.NotFound);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            diagnostics);

        var result = await client.GetOpportunitiesAsync();

        Assert.False(result.IsSuccess);

        // One call is one entry: the failure is not duplicated as a workflow line.
        Assert.Single(diagnostics.Entries);
        var entry = diagnostics.Entries[0];
        Assert.Equal(PiqDiagnosticSeverity.Warning, entry.Severity);
        Assert.Contains("404", entry.Message, StringComparison.Ordinal);
        Assert.Contains(" ms", entry.Message, StringComparison.Ordinal);
        Assert.Equal(1, diagnostics.WarningCount);
    }

    [Fact]
    public async Task TheTraceNamesTheWholeRequestLineWithItsQueryAndNoCredential()
    {
        var diagnostics = new PiqDiagnostics();
        diagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        const string search = """
            { "query": "covered call", "results": [], "note": null }
            """;

        var handler = new RecordingHandler(search);
        var credentials = new PiqCredentials();
        credentials.Remember("app-token", "bearer-token", "Development Analyst", Array.Empty<string>());
        var client = new PiqApiClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            diagnostics);

        await client.SearchMemoryAsync("covered call");

        Assert.Single(diagnostics.Entries);
        var entry = diagnostics.Entries[0];

        // The whole request line, query keys and values included (DEC-149) — and no credential, which travels in a header.
        Assert.Equal("GET /api/memory/search?q=covered%20call&take=20", entry.Request);
        Assert.DoesNotContain("covered call", entry.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("bearer", entry.Request, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("app-token", entry.Request, StringComparison.OrdinalIgnoreCase);

        // A refusal names the same path: the query string (skip/take) is not a diagnostic surface either.
        var refusedDiagnostics = new PiqDiagnostics();
        refusedDiagnostics.SetTraceLevel(PiqTraceLevel.Workflow);

        var refused = new RecordingHandler("{}", HttpStatusCode.NotFound);
        var refusingClient = new PiqApiClient(
            new HttpClient(refused) { BaseAddress = new Uri("http://localhost:5100/") },
            credentials,
            refusedDiagnostics);

        await refusingClient.GetOpportunitiesAsync();

        var refusal = Assert.Single(refusedDiagnostics.Entries);
        Assert.Equal("GET /api/opportunities?skip=0&take=50", refusal.Request);
        Assert.DoesNotContain("/api/", refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("GET", refusal.Message, StringComparison.Ordinal);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly string _payload;
        private readonly HttpStatusCode _statusCode;

        public RecordingHandler(string payload, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _payload = payload;
            _statusCode = statusCode;
        }

        public int Calls { get; private set; }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            Calls++;
            LastRequest = request;

            return Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_payload, Encoding.UTF8, "application/json"),
            });
        }
    }
}
