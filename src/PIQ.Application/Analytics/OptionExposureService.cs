using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The recorded option-chain exposure read (<c>WI-0134</c>): the Greeks a chain's recorded contracts carry, bucketed by
/// option type and weighted by recorded open interest.
/// </summary>
public interface IOptionExposureService
{
    /// <summary>Aggregates one opportunity's recorded option chain.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The exposure, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OptionExposureModel?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Projects the recorded chain of one opportunity into its open-interest-weighted Greeks (<c>WI-0134</c>).
/// </summary>
/// <remarks>
/// The service reads <see cref="IOptionChainRepository"/> and derives nothing but the sums the pure
/// <see cref="OptionChainExposureCalculator"/> computes. No position model exists, so the served result carries its basis
/// and an empty chain is a named absence rather than a set of zero exposures (<c>DEC-106</c>).
/// </remarks>
public sealed class OptionExposureService : IOptionExposureService
{
    private readonly IOptionChainRepository _contracts;

    /// <summary>Creates the service.</summary>
    /// <param name="contracts">Recorded option chain reader.</param>
    public OptionExposureService(IOptionChainRepository contracts)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        _contracts = contracts;
    }

    /// <inheritdoc />
    public async Task<OptionExposureModel?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var chain = await _contracts
            .ReadRecordedChainAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (chain is null)
        {
            return null;
        }

        var exposure = OptionChainExposureCalculator.Compute(chain);

        return new OptionExposureModel(
            exposure.OpportunityId,
            exposure.Symbol,
            exposure.ContractsRecorded,
            exposure.TotalOpenInterest,
            exposure.Basis,
            Map(exposure.Calls),
            Map(exposure.Puts),
            Map(exposure.Unclassified),
            exposure.Expirations,
            exposure.EvidenceFingerprint,
            exposure.Note);
    }

    private static OptionGreeksModel Map(RecordedOptionGreeks greeks) => new(
        greeks.Contracts,
        greeks.OpenInterest,
        greeks.DeltaExposure,
        greeks.GammaExposure,
        greeks.ThetaExposure,
        greeks.VegaExposure,
        greeks.RhoExposure);
}
