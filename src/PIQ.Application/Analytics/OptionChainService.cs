using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>One recorded option contract as the API reports it (<c>WI-0038</c>).</summary>
/// <param name="ContractId">Provider or internally assigned contract identifier.</param>
/// <param name="OptionType">Recorded option type ("Call" or "Put"), as stored.</param>
/// <param name="Strike">Recorded strike price.</param>
/// <param name="ExpirationDate">Recorded contract expiration.</param>
/// <param name="Bid">Recorded bid premium.</param>
/// <param name="Ask">Recorded ask premium.</param>
/// <param name="LastPrice">Recorded last traded premium.</param>
/// <param name="Volume">Recorded contracts traded in the session.</param>
/// <param name="OpenInterest">Recorded open interest.</param>
/// <param name="ImpliedVolatility">Recorded implied volatility, exactly as stored.</param>
/// <param name="Delta">Recorded delta.</param>
/// <param name="Gamma">Recorded gamma.</param>
/// <param name="Theta">Recorded theta.</param>
/// <param name="Vega">Recorded vega.</param>
/// <param name="Rho">Recorded rho.</param>
public sealed record RecordedOptionContractModel(
    string ContractId,
    string OptionType,
    decimal Strike,
    DateTime ExpirationDate,
    decimal Bid,
    decimal Ask,
    decimal LastPrice,
    long Volume,
    long OpenInterest,
    decimal ImpliedVolatility,
    decimal Delta,
    decimal Gamma,
    decimal Theta,
    decimal Vega,
    decimal Rho);

/// <summary>
/// The recorded option chain of one opportunity as the API serves it, with the count beside the rows so a reader can
/// tell a complete chain from a bounded read.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="TotalRecordedContracts">Contracts recorded for the opportunity.</param>
/// <param name="Contracts">The recorded contracts, ordered by expiration, then strike, then option type.</param>
/// <param name="Note">Why the chain is empty, when it is; <c>null</c> when contracts were returned.</param>
public sealed record OpportunityOptionChainModel(
    Guid OpportunityId,
    string Symbol,
    int TotalRecordedContracts,
    IReadOnlyList<RecordedOptionContractModel> Contracts,
    string? Note);

/// <summary>
/// The risk surfaces' read model (<c>WI-0038</c>): the option contracts recorded against one opportunity, projected
/// for the client without pricing a contract, estimating a Greek, or interpolating a surface the platform did not
/// record.
/// </summary>
public interface IOptionChainService
{
    /// <summary>Reads every recorded contract of one opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The chain, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<OpportunityOptionChainModel?> GetAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Projects the recorded option chain of one opportunity (<c>WI-0038</c>). It reads
/// <see cref="IOptionChainRepository"/> and does nothing else: an opportunity with no recorded contract is reported as
/// an empty chain with the reason, never as an error and never as a zero volatility.
/// </summary>
public sealed class OptionChainService : IOptionChainService
{
    /// <summary>
    /// What an empty chain says. A missing chain is a fact about the record — the options ingestion path writes one row
    /// per contract — rather than a failure of the read, and the surface shows this sentence instead of axes.
    /// </summary>
    public const string NoContractsRecordedNote =
        "No option contract is recorded for this opportunity. The options ingestion path writes one row per contract; " +
        "an empty chain is a recorded absence, not a failure of this read, and no surface can be plotted without it.";

    private readonly IOptionChainRepository _contracts;

    /// <summary>Creates the service.</summary>
    /// <param name="contracts">Recorded option chain reader.</param>
    public OptionChainService(IOptionChainRepository contracts)
    {
        ArgumentNullException.ThrowIfNull(contracts);
        _contracts = contracts;
    }

    /// <inheritdoc />
    public async Task<OpportunityOptionChainModel?> GetAsync(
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

        return new OpportunityOptionChainModel(
            chain.OpportunityId,
            chain.Symbol,
            chain.Contracts.Count,
            chain.Contracts.Select(Map).ToArray(),
            chain.Contracts.Count == 0 ? NoContractsRecordedNote : null);
    }

    private static RecordedOptionContractModel Map(OptionContract contract) => new(
        contract.ContractId,
        contract.OptionType,
        contract.Strike,
        contract.ExpirationDate,
        contract.Bid,
        contract.Ask,
        contract.LastPrice,
        contract.Volume,
        contract.OpenInterest,
        contract.ImpliedVolatility,
        contract.Delta,
        contract.Gamma,
        contract.Theta,
        contract.Vega,
        contract.Rho);
}
