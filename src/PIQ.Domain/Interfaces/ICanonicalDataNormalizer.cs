using PIQ.Domain.Connectors;
using PIQ.Domain.Normalization;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// The only component allowed to know a provider's payload shape. It maps raw payloads to canonical
/// entities, derives fingerprints, preserves the raw bytes for the catalog and projects searchable text
/// (PIQ 07 §5).
/// </summary>
public interface ICanonicalDataNormalizer
{
    /// <summary>Returns whether a reader is registered for the payload's provider and category.</summary>
    /// <param name="response">Payload to check.</param>
    /// <returns><c>true</c> when <see cref="Normalize"/> can map it.</returns>
    bool CanNormalize(ProviderResponse response);

    /// <summary>Maps a provider payload into canonical entities, search documents and a catalog artifact.</summary>
    /// <param name="response">Payload returned by a connector.</param>
    /// <returns>The canonical facts derived from the payload.</returns>
    /// <exception cref="NotSupportedException">No reader is registered for the provider/category pair.</exception>
    NormalizationOutcome Normalize(ProviderResponse response);
}
