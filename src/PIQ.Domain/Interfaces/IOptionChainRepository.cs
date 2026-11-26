using PIQ.Domain.Analytics;

namespace PIQ.Domain.Interfaces;

/// <summary>
/// Reads the option contracts recorded against one opportunity (<c>WI-0038</c>). The analytical risk surfaces are the
/// consumer: they plot the recorded implied volatility and Greeks the ingestion path stored, and never price an option
/// or estimate a Greek themselves (<c>AGENTS.md</c> §2, <c>DEC-035</c>).
/// </summary>
public interface IOptionChainRepository
{
    /// <summary>Reads every recorded contract of one opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The chain, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<RecordedOptionChain?> ReadRecordedChainAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
