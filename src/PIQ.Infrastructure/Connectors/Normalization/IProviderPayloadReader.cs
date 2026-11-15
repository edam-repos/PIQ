using PIQ.Domain.Connectors;
using PIQ.Domain.Normalization;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>
/// Reads one vendor's payload shape into canonical facts. A reader is the only place a vendor's field
/// names, nesting and quirks are allowed to appear (PIQ 07 §5.1); everything it emits is canonical.
/// </summary>
public interface IProviderPayloadReader
{
    /// <summary>Returns whether this reader handles the provider/category pair.</summary>
    /// <param name="providerId">Provider identifier from the payload.</param>
    /// <param name="category">Payload category.</param>
    /// <returns><c>true</c> when the reader can map the payload.</returns>
    bool CanRead(string providerId, DataCategory category);

    /// <summary>Maps the payload into canonical facts.</summary>
    /// <param name="response">Payload with provenance.</param>
    /// <returns>The canonical outcome.</returns>
    NormalizationOutcome Read(ProviderResponse response);
}
