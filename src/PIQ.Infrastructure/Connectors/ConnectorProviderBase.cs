using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Shared plumbing for the free-tier connectors: the capability profile every connector must publish, and
/// the construction of a <see cref="ProviderResponse"/> that carries raw bytes plus provenance. Connectors
/// do not map fields — that is the normalizer's single responsibility (PIQ 07 §5.1).
/// </summary>
public abstract class ConnectorProviderBase : IConnectorProvider
{
    /// <summary>Creates the connector.</summary>
    /// <param name="options">Connector configuration.</param>
    /// <param name="httpClient">Provider transport.</param>
    /// <param name="timeProvider">Clock for retrieval instants.</param>
    protected ConnectorProviderBase(
        ConnectorOptions options,
        IProviderHttpClient httpClient,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(timeProvider);

        Options = options;
        HttpClient = httpClient;
        TimeProvider = timeProvider;
    }

    /// <inheritdoc />
    public abstract ProviderCapabilityProfile Profile { get; }

    /// <inheritdoc />
    public virtual bool IsConfigured => true;

    /// <summary>Connector configuration.</summary>
    protected ConnectorOptions Options { get; }

    /// <summary>Provider transport.</summary>
    protected IProviderHttpClient HttpClient { get; }

    /// <summary>Clock used to timestamp retrieval.</summary>
    protected TimeProvider TimeProvider { get; }

    /// <summary>Builds the payload envelope a connector returns.</summary>
    /// <param name="call">Transport result.</param>
    /// <param name="category">Payload category.</param>
    /// <param name="format">Payload form.</param>
    /// <param name="dataset">Dataset name within the provider.</param>
    /// <param name="symbol">Security or series the payload describes.</param>
    /// <returns>The raw payload with provenance attached.</returns>
    protected ProviderResponse CreateResponse(
        ProviderCallResult call,
        DataCategory category,
        ProviderPayloadFormat format,
        string dataset,
        string? symbol)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new ProviderResponse
        {
            ProviderId = Profile.ProviderId,
            Category = category,
            Format = format,
            Payload = call.Content,
            Provenance = Profile.CreateProvenance(call.RetrievedAt, jobId: null, sourceUri: call.Uri),
            Symbol = symbol,
            Dataset = dataset,
        };
    }
}
