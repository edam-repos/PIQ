using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The recorded Greeks of one bucket of an option chain, weighted by the open interest the chain records
/// (<c>WI-0134</c>, <c>DEC-106</c>).
/// </summary>
/// <remarks>
/// Each field is the sum, over the bucket's contracts, of the recorded Greek multiplied by that contract's recorded open
/// interest. Open interest is the weight because it is the only size the chain records: there is no position, quantity or
/// notional to multiply by, and inventing one would turn a recorded number into a fabricated exposure. A contract's
/// Greek is never re-estimated, interpolated or sign-adjusted — the platform multiplies what the provider wrote.
/// </remarks>
/// <param name="Contracts">How many recorded contracts the bucket holds.</param>
/// <param name="OpenInterest">Sum of the bucket's recorded open interest.</param>
/// <param name="DeltaExposure">Sum of recorded delta × recorded open interest, four places.</param>
/// <param name="GammaExposure">Sum of recorded gamma × recorded open interest, four places.</param>
/// <param name="ThetaExposure">Sum of recorded theta × recorded open interest, four places.</param>
/// <param name="VegaExposure">Sum of recorded vega × recorded open interest, four places.</param>
/// <param name="RhoExposure">Sum of recorded rho × recorded open interest, four places.</param>
public sealed record RecordedOptionGreeks(
    int Contracts,
    long OpenInterest,
    decimal DeltaExposure,
    decimal GammaExposure,
    decimal ThetaExposure,
    decimal VegaExposure,
    decimal RhoExposure);

/// <summary>
/// The recorded option-chain exposure of one opportunity (<c>WI-0134</c>): the chain's contracts bucketed by their
/// recorded option type, with the open-interest-weighted Greeks each bucket carries.
/// </summary>
/// <remarks>
/// <para>
/// <b>It is not a portfolio exposure, and the result says so.</b> No position, quantity or notional is recorded anywhere in
/// the platform, so there is nothing to multiply a contract's Greek by except the open interest the chain itself records.
/// <see cref="Basis"/> travels with every result for exactly that reason (<c>DEC-106</c>).
/// </para>
/// <para>
/// <b>An unclassified contract is counted, not dropped.</b> A recorded option type that is neither call nor put lands in
/// <see cref="Unclassified"/> and still contributes to <see cref="TotalOpenInterest"/>; a bucket the platform cannot
/// attribute is visible rather than silently excluded.
/// </para>
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity the chain belongs to.</param>
/// <param name="Symbol">Ticker the chain is filed under.</param>
/// <param name="ContractsRecorded">Contracts the chain holds.</param>
/// <param name="TotalOpenInterest">Sum of every recorded contract's open interest.</param>
/// <param name="Basis">What the exposure is weighted by, so the numbers cannot be read as a portfolio's.</param>
/// <param name="Calls">The recorded call contracts' weighted Greeks.</param>
/// <param name="Puts">The recorded put contracts' weighted Greeks.</param>
/// <param name="Unclassified">Contracts whose recorded option type is neither call nor put.</param>
/// <param name="Expirations">Distinct recorded expirations, oldest first.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of every recorded contract the exposure was summed from.</param>
/// <param name="Note">Why the exposure is empty or zero, or <c>null</c> when it was computed over priced contracts.</param>
public sealed record RecordedOptionExposure(
    Guid OpportunityId,
    string Symbol,
    int ContractsRecorded,
    long TotalOpenInterest,
    string Basis,
    RecordedOptionGreeks Calls,
    RecordedOptionGreeks Puts,
    RecordedOptionGreeks Unclassified,
    IReadOnlyList<DateTime> Expirations,
    string EvidenceFingerprint,
    string? Note);

/// <summary>
/// Aggregates the Greeks a recorded option chain carries (<c>WI-0134</c>) in one pure function.
/// </summary>
/// <remarks>
/// This is the analytic the risk surfaces have wanted since <c>WAVE-1.18</c>: a chain that is recorded but not summarised
/// forces the browser to add Greeks, which is <c>DEC-035</c>'s forbidden arithmetic. The platform sums the recorded values
/// per bucket and serves the sums with the contracts they came from; a chain with no contract is a named absence, not an
/// exposure of zero.
/// </remarks>
public static class OptionChainExposureCalculator
{
    /// <summary>Decimal places an exposure is rounded to before it is served.</summary>
    public const int ValueScale = 4;

    /// <summary>What a served exposure is weighted by, stated on every result.</summary>
    public const string ExposureBasis =
        "Open interest times each contract's recorded Greek. No position, quantity or notional is recorded, so this is an " +
        "aggregate of the recorded chain, not a portfolio exposure.";

    /// <summary>What a chain with no recorded contract says.</summary>
    public const string NoContractsNote =
        "No option contract is recorded for this opportunity, so no exposure can be aggregated. The options ingestion path " +
        "writes one row per contract; an empty chain is a recorded absence, and no exposure is zero when nothing is recorded.";

    /// <summary>What a chain of unpriced contracts says.</summary>
    public const string NoOpenInterestNote =
        "Contracts are recorded but every recorded open interest is zero, so every weighted exposure is zero. The exposure " +
        "is the recorded chain's, not the platform's estimate of a position.";

    private static readonly RecordedOptionGreeks EmptyGreeks = new(0, 0, 0m, 0m, 0m, 0m, 0m);

    /// <summary>Aggregates one opportunity's recorded chain.</summary>
    /// <param name="chain">The recorded contracts of one opportunity.</param>
    /// <returns>The three buckets, the totals and a digest of the contracts.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="chain"/> is null.</exception>
    public static RecordedOptionExposure Compute(RecordedOptionChain chain)
    {
        ArgumentNullException.ThrowIfNull(chain);

        var contracts = chain.Contracts;

        if (contracts.Count == 0)
        {
            return new RecordedOptionExposure(
                chain.OpportunityId,
                chain.Symbol,
                0,
                0,
                ExposureBasis,
                EmptyGreeks,
                EmptyGreeks,
                EmptyGreeks,
                [],
                Fingerprint([]),
                NoContractsNote);
        }

        var calls = new List<OptionContract>();
        var puts = new List<OptionContract>();
        var unclassified = new List<OptionContract>();

        foreach (var contract in contracts)
        {
            if (string.Equals(contract.OptionType, "Call", StringComparison.OrdinalIgnoreCase))
            {
                calls.Add(contract);
            }
            else if (string.Equals(contract.OptionType, "Put", StringComparison.OrdinalIgnoreCase))
            {
                puts.Add(contract);
            }
            else
            {
                unclassified.Add(contract);
            }
        }

        var totalOpenInterest = contracts.Sum(contract => contract.OpenInterest);

        return new RecordedOptionExposure(
            chain.OpportunityId,
            chain.Symbol,
            contracts.Count,
            totalOpenInterest,
            ExposureBasis,
            Bucket(calls),
            Bucket(puts),
            Bucket(unclassified),
            contracts
                .Select(contract => contract.ExpirationDate)
                .Distinct()
                .Order()
                .ToArray(),
            Fingerprint(contracts),
            totalOpenInterest == 0 ? NoOpenInterestNote : null);
    }

    private static RecordedOptionGreeks Bucket(IReadOnlyList<OptionContract> contracts)
    {
        if (contracts.Count == 0)
        {
            return EmptyGreeks;
        }

        var openInterest = 0L;
        var delta = 0m;
        var gamma = 0m;
        var theta = 0m;
        var vega = 0m;
        var rho = 0m;

        foreach (var contract in contracts)
        {
            openInterest += contract.OpenInterest;
            delta += contract.Delta * contract.OpenInterest;
            gamma += contract.Gamma * contract.OpenInterest;
            theta += contract.Theta * contract.OpenInterest;
            vega += contract.Vega * contract.OpenInterest;
            rho += contract.Rho * contract.OpenInterest;
        }

        return new RecordedOptionGreeks(
            contracts.Count,
            openInterest,
            Round(delta),
            Round(gamma),
            Round(theta),
            Round(vega),
            Round(rho));
    }

    private static decimal Round(decimal value) =>
        Math.Round(value, ValueScale, MidpointRounding.AwayFromZero);

    private static string Fingerprint(IReadOnlyList<OptionContract> contracts)
    {
        var builder = new StringBuilder();
        builder.Append("oe|");

        // Sorted so the digest describes the chain's content, not the order a repository happened to return it in.
        foreach (var contract in contracts
            .OrderBy(contract => contract.ExpirationDate)
            .ThenBy(contract => contract.Strike)
            .ThenBy(contract => contract.OptionType, StringComparer.Ordinal)
            .ThenBy(contract => contract.ContractId, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{contract.ContractId}|{contract.OptionType}|{contract.Strike.ToString(CultureInfo.InvariantCulture)}|{contract.ExpirationDate:yyyy-MM-dd}|{contract.OpenInterest}|{contract.Delta.ToString(CultureInfo.InvariantCulture)}|{contract.Gamma.ToString(CultureInfo.InvariantCulture)}|{contract.Theta.ToString(CultureInfo.InvariantCulture)}|{contract.Vega.ToString(CultureInfo.InvariantCulture)}|{contract.Rho.ToString(CultureInfo.InvariantCulture)};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}
