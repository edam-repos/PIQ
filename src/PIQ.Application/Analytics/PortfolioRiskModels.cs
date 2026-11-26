using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>
/// One off-diagonal cell of the served correlation matrix (<c>WI-0132</c>): the recorded coefficient and the overlap it was
/// computed from.
/// </summary>
/// <param name="FirstSymbol">Ticker of the first member.</param>
/// <param name="SecondSymbol">Ticker of the second member.</param>
/// <param name="SessionsUsed">Recorded sessions that carry a return in both series.</param>
/// <param name="FirstSession">Oldest common return session, or <c>null</c> when there is none.</param>
/// <param name="LastSession">Newest common return session, or <c>null</c> when there is none.</param>
/// <param name="Coefficient">Pearson coefficient; <c>null</c> when the pair is absent.</param>
/// <param name="Note">Why the coefficient is absent, or <c>null</c> when it was computed.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the pair's aligned sessions and returns.</param>
public sealed record CorrelationPairModel(
    string FirstSymbol,
    string SecondSymbol,
    int SessionsUsed,
    DateTime? FirstSession,
    DateTime? LastSession,
    decimal? Coefficient,
    string? Note,
    string EvidenceFingerprint);

/// <summary>
/// The recorded correlation matrix of a named cohort as the API serves it (<c>WI-0132</c>).
/// </summary>
/// <param name="Members">Tickers in the cohort, sorted ordinally: the matrix's axes.</param>
/// <param name="Pairs">One entry per pair, ordered by first symbol then second; the diagonal is not served.</param>
/// <param name="MinimumSessions">Aligned returns a pair needs before a coefficient is served.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the members and every pair's evidence.</param>
/// <param name="Note">Why the matrix is empty or short, or <c>null</c> when at least one pair was computed.</param>
/// <param name="MissingOpportunityIds">Requested identifiers with no recorded opportunity, reported rather than invented.</param>
public sealed record CorrelationMatrixModel(
    IReadOnlyList<string> Members,
    IReadOnlyList<CorrelationPairModel> Pairs,
    int MinimumSessions,
    string EvidenceFingerprint,
    string? Note,
    IReadOnlyList<Guid> MissingOpportunityIds);

/// <summary>
/// One sector's share of the cohort as the API serves it (<c>WI-0133</c>).
/// </summary>
/// <param name="Sector">Recorded sector name, or the unclassified group.</param>
/// <param name="IsClassified">Whether the sector is a recorded classification.</param>
/// <param name="Members">How many cohort members the sector holds.</param>
/// <param name="Symbols">Their tickers, sorted ordinally.</param>
/// <param name="WeightPercent">The sector's share under the served weight basis.</param>
/// <param name="ExceedsLimit">Whether the share is greater than the served limit.</param>
public sealed record SectorConcentrationSliceModel(
    string Sector,
    bool IsClassified,
    int Members,
    IReadOnlyList<string> Symbols,
    decimal WeightPercent,
    bool ExceedsLimit);

/// <summary>
/// The recorded sector concentration of a named cohort as the API serves it (<c>WI-0133</c>).
/// </summary>
/// <param name="CohortSize">Recorded members the concentration was computed over.</param>
/// <param name="LimitPercent">The effective limit the platform tested.</param>
/// <param name="WeightBasis">The stated basis of every weight.</param>
/// <param name="Sectors">One slice per sector and the unclassified group, heaviest first.</param>
/// <param name="BreachCount">How many groups strictly exceed the limit.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the limit, the members' sectors and the slices.</param>
/// <param name="MissingOpportunityIds">Requested identifiers with no recorded opportunity.</param>
/// <param name="Note">Why the concentration is empty, or <c>null</c> when it was computed.</param>
public sealed record SectorConcentrationModel(
    int CohortSize,
    decimal LimitPercent,
    string WeightBasis,
    IReadOnlyList<SectorConcentrationSliceModel> Sectors,
    int BreachCount,
    string EvidenceFingerprint,
    IReadOnlyList<Guid> MissingOpportunityIds,
    string? Note);

/// <summary>
/// The served Greeks of one bucket of a recorded option chain (<c>WI-0134</c>), weighted by recorded open interest.
/// </summary>
/// <param name="Contracts">Contracts in the bucket.</param>
/// <param name="OpenInterest">Sum of the bucket's recorded open interest.</param>
/// <param name="DeltaExposure">Sum of recorded delta × recorded open interest.</param>
/// <param name="GammaExposure">Sum of recorded gamma × recorded open interest.</param>
/// <param name="ThetaExposure">Sum of recorded theta × recorded open interest.</param>
/// <param name="VegaExposure">Sum of recorded vega × recorded open interest.</param>
/// <param name="RhoExposure">Sum of recorded rho × recorded open interest.</param>
public sealed record OptionGreeksModel(
    int Contracts,
    long OpenInterest,
    decimal DeltaExposure,
    decimal GammaExposure,
    decimal ThetaExposure,
    decimal VegaExposure,
    decimal RhoExposure);

/// <summary>
/// The recorded option-chain exposure of one opportunity as the API serves it (<c>WI-0134</c>).
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the chain is filed under.</param>
/// <param name="ContractsRecorded">Contracts the chain holds.</param>
/// <param name="TotalOpenInterest">Sum of every recorded contract's open interest.</param>
/// <param name="Basis">What the exposure is weighted by, so it cannot be read as a portfolio's.</param>
/// <param name="Calls">The recorded calls' weighted Greeks.</param>
/// <param name="Puts">The recorded puts' weighted Greeks.</param>
/// <param name="Unclassified">Contracts whose recorded option type is neither call nor put.</param>
/// <param name="Expirations">Distinct recorded expirations, oldest first.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of every recorded contract.</param>
/// <param name="Note">Why the exposure is empty or zero, or <c>null</c> when it was computed over priced contracts.</param>
public sealed record OptionExposureModel(
    Guid OpportunityId,
    string Symbol,
    int ContractsRecorded,
    long TotalOpenInterest,
    string Basis,
    OptionGreeksModel Calls,
    OptionGreeksModel Puts,
    OptionGreeksModel Unclassified,
    IReadOnlyList<DateTime> Expirations,
    string EvidenceFingerprint,
    string? Note);

/// <summary>
/// The cohort a risk analytical read is computed over (<c>WI-0132</c>, <c>WI-0133</c>): a named set of recorded
/// opportunities, deduplicated and bounded.
/// </summary>
/// <remarks>
/// There is no recorded portfolio to read (<c>DEC-106</c>), so the caller names the cohort and the platform resolves it.
/// The bounds exist so one request cannot ask the host to read an unbounded number of histories.
/// </remarks>
public static class RiskCohort
{
    /// <summary>Smallest cohort a risk read accepts.</summary>
    public const int MinimumMembers = CorrelationMatrixCalculator.MinimumMembers;

    /// <summary>Largest cohort a risk read accepts.</summary>
    public const int MaximumMembers = CorrelationMatrixCalculator.MaximumMembers;

    /// <summary>Deduplicates the requested identifiers and validates the cohort size.</summary>
    /// <param name="opportunityIds">Requested canonical opportunity identifiers, in any order.</param>
    /// <returns>The resolved identifiers, and the reason the cohort was refused when it was.</returns>
    public static RiskCohortValidation Validate(IReadOnlyList<Guid> opportunityIds)
    {
        ArgumentNullException.ThrowIfNull(opportunityIds);

        var ids = opportunityIds.Distinct().ToArray();

        if (ids.Length < MinimumMembers)
        {
            return new RiskCohortValidation(
                ids,
                $"A risk cohort needs at least {MinimumMembers} distinct opportunity identifiers; {ids.Length} were supplied. One member is a series, not a cohort.");
        }

        if (ids.Length > MaximumMembers)
        {
            return new RiskCohortValidation(
                ids,
                $"A risk cohort holds at most {MaximumMembers} distinct opportunity identifiers; {ids.Length} were supplied.");
        }

        return new RiskCohortValidation(ids, null);
    }
}

/// <summary>
/// The outcome of validating a risk cohort: the deduplicated identifiers, or the reason the cohort was refused.
/// </summary>
/// <param name="OpportunityIds">The deduplicated identifiers.</param>
/// <param name="Reason">Why the cohort was refused, or <c>null</c> when it was accepted.</param>
public sealed record RiskCohortValidation(IReadOnlyList<Guid> OpportunityIds, string? Reason)
{
    /// <summary>Whether the cohort can be read.</summary>
    public bool IsValid => Reason is null;
}
