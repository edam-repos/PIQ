using System.Net;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Connectors;

namespace PIQ.Infrastructure.Connectors;

/// <summary>Result of one provider call.</summary>
/// <param name="Uri">Exact URI that was requested.</param>
/// <param name="Content">Response body text.</param>
/// <param name="RetrievedAt">Instant the body was received.</param>
public sealed record ProviderCallResult(string Uri, string Content, DateTimeOffset RetrievedAt);

/// <summary>
/// Transport used by every connector: one HTTP call under the provider's declared quota, a per-attempt
/// timeout and a small retry budget. Providers are isolated by design — a failing provider must not block
/// a run (PIQ 07 §6) — so failures surface as <see cref="ProviderTransportException"/> that the caller
/// records and moves past.
/// </summary>
public interface IProviderHttpClient
{
    /// <summary>Performs a GET and returns the body text.</summary>
    /// <param name="profile">Provider profile that owns the quota and identity.</param>
    /// <param name="uri">Absolute request URI.</param>
    /// <param name="additionalHeaders">Optional extra headers (for example an API key or contact agent).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The response body and its retrieval instant.</returns>
    Task<ProviderCallResult> GetAsync(
        ProviderCapabilityProfile profile,
        string uri,
        IReadOnlyDictionary<string, string>? additionalHeaders = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Raised when a provider call fails after the retry budget is spent.</summary>
public sealed class ProviderTransportException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">What failed and where.</param>
    /// <param name="providerId">Provider being called.</param>
    /// <param name="uri">Requested URI.</param>
    /// <param name="statusCode">HTTP status, when a response was received.</param>
    /// <param name="innerException">Underlying transport failure, when any.</param>
    public ProviderTransportException(
        string message,
        string providerId,
        string uri,
        HttpStatusCode? statusCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ProviderId = providerId;
        Uri = uri;
        StatusCode = statusCode;
    }

    /// <summary>Provider being called.</summary>
    public string ProviderId { get; }

    /// <summary>Requested URI.</summary>
    public string Uri { get; }

    /// <summary>HTTP status, when a response was received.</summary>
    public HttpStatusCode? StatusCode { get; }
}

/// <inheritdoc />
public sealed class ProviderHttpClient : IProviderHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly ProviderRequestGate _gate;
    private readonly TimeProvider _timeProvider;
    private readonly ConnectorOptions _options;
    private readonly ILogger<ProviderHttpClient> _logger;

    /// <summary>Creates the transport.</summary>
    /// <param name="httpClient">HTTP client to use for every provider call.</param>
    /// <param name="gate">Quota gate enforcing the provider's declared request rate.</param>
    /// <param name="timeProvider">Clock used for retrieval instants and backoff.</param>
    /// <param name="options">Connector configuration.</param>
    /// <param name="logger">Logger for transport diagnostics.</param>
    public ProviderHttpClient(
        HttpClient httpClient,
        ProviderRequestGate gate,
        TimeProvider timeProvider,
        ConnectorOptions options,
        ILogger<ProviderHttpClient> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient;
        _gate = gate;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ProviderCallResult> GetAsync(
        ProviderCapabilityProfile profile,
        string uri,
        IReadOnlyDictionary<string, string>? additionalHeaders = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);

        var attempts = Math.Max(1, _options.RetryAttempts + 1);
        ProviderTransportException? lastFailure = null;

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            await _gate.WaitAsync(profile, cancellationToken).ConfigureAwait(false);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.RequestTimeoutSeconds)));

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
                request.Headers.TryAddWithoutValidation("Accept", "application/json, application/xml, text/xml;q=0.9, */*;q=0.8");

                if (additionalHeaders is not null)
                {
                    foreach (var (name, value) in additionalHeaders)
                    {
                        request.Headers.TryAddWithoutValidation(name, value);
                    }
                }

                using var response = await _httpClient
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                    .ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content
                        .ReadAsStringAsync(timeout.Token)
                        .ConfigureAwait(false);

                    return new ProviderCallResult(uri, content, _timeProvider.GetUtcNow());
                }

                var status = response.StatusCode;
                lastFailure = new ProviderTransportException(
                    $"Provider '{profile.ProviderId}' answered {(int)status} {status} for '{uri}'.",
                    profile.ProviderId,
                    uri,
                    status);

                // 4xx other than 429 is the caller's fault: retrying cannot help (SEC rejects a bad CIK,
                // Finnhub rejects a bad key). Surface it immediately.
                if (status is not (HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout)
                    && (int)status < 500)
                {
                    throw lastFailure;
                }

                _logger.LogWarning(
                    "Attempt {Attempt}/{Attempts} for provider '{ProviderId}' failed with {Status}; {Behaviour}",
                    attempt,
                    attempts,
                    profile.ProviderId,
                    (int)status,
                    attempt < attempts ? "retrying" : "giving up");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastFailure = new ProviderTransportException(
                    $"Provider '{profile.ProviderId}' did not answer '{uri}' within " +
                    $"{_options.RequestTimeoutSeconds}s (attempt {attempt}/{attempts}).",
                    profile.ProviderId,
                    uri);
            }
            catch (HttpRequestException exception)
            {
                lastFailure = new ProviderTransportException(
                    $"Provider '{profile.ProviderId}' could not be reached at '{uri}': {exception.Message}",
                    profile.ProviderId,
                    uri,
                    innerException: exception);
            }

            if (attempt < attempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        throw lastFailure ?? new ProviderTransportException(
            $"Provider '{profile.ProviderId}' failed without a diagnosis for '{uri}'.",
            profile.ProviderId,
            uri);
    }
}
