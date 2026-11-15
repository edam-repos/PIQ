using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Capability router over the connectors registered in the container. Consumers ask for a category and a
/// capability; the registry answers with a connector, so no application service ever names a vendor
/// (PIQ 07 §3). Unconfigured connectors are absent from the router rather than present and failing.
/// </summary>
public sealed class ConnectorProviderRegistry : IConnectorProviderRegistry
{
    private readonly IReadOnlyList<IConnectorProvider> _providers;

    /// <summary>Creates the registry.</summary>
    /// <param name="providers">Every connector registered in the container.</param>
    public ConnectorProviderRegistry(IEnumerable<IConnectorProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers.Distinct().ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyList<ProviderCapabilityProfile> Profiles =>
        _providers.Where(provider => provider.IsConfigured)
            .Select(provider => provider.Profile)
            .ToArray();

    /// <inheritdoc />
    public IReadOnlyList<ConnectorAvailability> Availability =>
        _providers.Select(provider => new ConnectorAvailability(
                provider.Profile.ProviderId,
                provider.Profile.DisplayName,
                provider.Profile.Categories,
                provider.IsConfigured,
                provider.Profile.Feed))
            .ToArray();

    /// <inheritdoc />
    public TProvider? Resolve<TProvider>(DataCategory category, ProviderCapability capability)
        where TProvider : class, IConnectorProvider =>
        _providers.OfType<TProvider>()
            .FirstOrDefault(provider =>
                provider.IsConfigured &&
                provider.Profile.Serves(category) &&
                provider.Profile.Supports(capability));

    /// <inheritdoc />
    public IReadOnlyList<TProvider> ResolveAll<TProvider>(DataCategory category)
        where TProvider : class, IConnectorProvider =>
        _providers.OfType<TProvider>()
            .Where(provider => provider.IsConfigured && provider.Profile.Serves(category))
            .ToArray();
}

/// <summary>
/// Routes a raw payload to the reader that knows its shape. This type is the boundary between
/// provider-specific and canonical: below it every field name is a vendor's, above it none is (PIQ 07 §5.1).
/// </summary>
public sealed class CanonicalDataNormalizer : ICanonicalDataNormalizer
{
    private readonly IReadOnlyList<IProviderPayloadReader> _readers;

    /// <summary>Creates the normalizer.</summary>
    /// <param name="readers">Readers registered for provider and category pairs.</param>
    public CanonicalDataNormalizer(IEnumerable<IProviderPayloadReader> readers)
    {
        ArgumentNullException.ThrowIfNull(readers);
        _readers = readers.ToArray();
    }

    /// <inheritdoc />
    public bool CanNormalize(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return _readers.Any(reader => reader.CanRead(response.ProviderId, response.Category));
    }

    /// <inheritdoc />
    public Domain.Normalization.NormalizationOutcome Normalize(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var reader = _readers.FirstOrDefault(candidate => candidate.CanRead(response.ProviderId, response.Category))
            ?? throw new NotSupportedException(
                $"No payload reader is registered for provider '{response.ProviderId}' and category " +
                $"'{response.Category}' (dataset '{response.Dataset}'). Register an IProviderPayloadReader for " +
                "that pair; the normalizer must not guess a vendor's shape.");

        return reader.Read(response);
    }
}
