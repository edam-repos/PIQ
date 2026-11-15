using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Domain.Connectors;
using PIQ.Infrastructure.Connectors;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// The transport is where provider etiquette lives: a per-attempt timeout, a retry budget spent only on
/// answers that can change (429 and 5xx), an immediate failure on a caller error, and every call passing the
/// provider's declared quota gate (PIQ 07 §3, §6).
/// </summary>
public sealed class ConnectorTransportTests
{
    private static readonly ProviderCapabilityProfile Profile = TestProfiles.MarketData(
        "transport-test",
        ProviderCapability.Delayed,
        ["payload"],
        "transport-feed");

    [Fact]
    public async Task Get_ReturnsTheBodyAndTheRetrievalInstant()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, """{ "ok": true }""");
        var transport = CreateTransport(handler, retryAttempts: 0);

        var result = await transport.GetAsync(Profile, "https://provider.test/payload");

        Assert.Equal("""{ "ok": true }""", result.Content);
        Assert.Equal("https://provider.test/payload", result.Uri);
        Assert.Equal(FixedTimeProvider.Instant, result.RetrievedAt);
    }

    [Fact]
    public async Task Get_FailsImmediatelyOnACallerError()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.NotFound, "gone");
        var transport = CreateTransport(handler, retryAttempts: 3);

        var exception = await Assert.ThrowsAsync<ProviderTransportException>(
            () => transport.GetAsync(Profile, "https://provider.test/missing"));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Get_RetriesAServerErrorWithinTheBudget()
    {
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.ServiceUnavailable, "busy")
            .Enqueue(HttpStatusCode.OK, """{ "ok": true }""");
        var transport = CreateTransport(handler, retryAttempts: 1);

        var result = await transport.GetAsync(Profile, "https://provider.test/payload");

        Assert.Equal(2, handler.Calls);
        Assert.Equal("""{ "ok": true }""", result.Content);
    }

    [Fact]
    public async Task Get_GivesUpAfterTheRetryBudgetIsSpent()
    {
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.TooManyRequests, "slow down")
            .Enqueue(HttpStatusCode.TooManyRequests, "slow down");
        var transport = CreateTransport(handler, retryAttempts: 1);

        var exception = await Assert.ThrowsAsync<ProviderTransportException>(
            () => transport.GetAsync(Profile, "https://provider.test/payload"));

        Assert.Equal(HttpStatusCode.TooManyRequests, exception.StatusCode);
        Assert.Equal(2, handler.Calls);
        Assert.Equal("transport-test", exception.ProviderId);
    }

    [Fact]
    public async Task Get_SendsTheContactAgentAndCallerHeaders()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, "{}");
        var transport = CreateTransport(handler, retryAttempts: 0);

        await transport.GetAsync(
            Profile,
            "https://provider.test/payload",
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-Provider-Token"] = "secret" });

        var request = handler.Requests[0];
        Assert.Equal("PIQ.Tests/1.0", request.Headers.UserAgent.ToString());
        Assert.True(request.Headers.TryGetValues("X-Provider-Token", out var values));
        Assert.Equal(["secret"], values!);
    }

    [Fact]
    public async Task Gate_AdmitsUpToTheDeclaredMinuteQuotaWithoutDelaying()
    {
        var gate = new ProviderRequestGate(new FixedTimeProvider());
        var profile = new ProviderCapabilityProfile
        {
            ProviderId = "quota-test",
            DisplayName = "quota-test",
            Categories = [DataCategory.MarketData],
            Mode = ProviderMode.Active,
            Capabilities = ProviderCapability.Delayed,
            Freshness = ProviderFreshness.Delayed15Minutes,
            Feed = "quota-test",
            TermsVersion = "test-terms",
            Quota = new ProviderQuota(3, 0, 0),
        };

        for (var request = 0; request < 3; request++)
        {
            await gate.WaitAsync(profile, CancellationToken.None);
        }
    }

    private static ProviderHttpClient CreateTransport(StubHttpHandler handler, int retryAttempts)
    {
        var options = new ConnectorOptions
        {
            RequestTimeoutSeconds = 5,
            RetryAttempts = retryAttempts,
            UserAgent = "PIQ.Tests/1.0",
        };

        return new ProviderHttpClient(
            new HttpClient(handler),
            new ProviderRequestGate(new FixedTimeProvider()),
            new FixedTimeProvider(),
            options,
            NullLogger<ProviderHttpClient>.Instance);
    }

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new();
        private readonly List<HttpRequestMessage> _requests = [];

        public int Calls => _requests.Count;

        public IReadOnlyList<HttpRequestMessage> Requests => _requests;

        public StubHttpHandler Enqueue(HttpStatusCode statusCode, string body)
        {
            _responses.Enqueue(new HttpResponseMessage(statusCode) { Content = new StringContent(body) });

            return this;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _requests.Add(request);

            if (!_responses.TryDequeue(out var response))
            {
                throw new InvalidOperationException("The test queued no response for this request.");
            }

            return Task.FromResult(response);
        }
    }
}
