namespace PIQ.Client.Shared;

/// <summary>
/// One authored scenario as the client binds it (<c>WAVE-4.3</c>, <c>WI-0244</c>): its probability, the growth rate the
/// discounted cash flow projects, the discount rate, the peer multiple and the dividend growth rate.
/// </summary>
/// <param name="Kind">Which case it is: <c>Bear</c>, <c>Base</c> or <c>Bull</c>.</param>
/// <param name="Probability">Probability, in <c>(0, 1]</c>.</param>
/// <param name="GrowthRate">Growth rate the discounted cash flow projects.</param>
/// <param name="DiscountRate">Discount rate, strictly above the set's terminal growth rate.</param>
/// <param name="PeerMultiple">Peer multiple the multiples method applies.</param>
/// <param name="DividendGrowthRate">Dividend growth rate the dividend discount model compounds by.</param>
public sealed record ValuationAssumptionScenario(
    string Kind,
    decimal Probability,
    decimal GrowthRate,
    decimal DiscountRate,
    decimal PeerMultiple,
    decimal DividendGrowthRate);

/// <summary>One authored peer reference as the client binds it (<c>WAVE-4.3</c>, <c>WI-0261</c>).</summary>
/// <param name="Symbol">The peer's symbol.</param>
/// <param name="Metric"><c>P/E</c> or <c>P/FFO</c>.</param>
/// <param name="Multiple">The multiple the analyst recorded.</param>
/// <param name="Source">Where it was read from.</param>
/// <param name="AsOf">The date it describes.</param>
/// <param name="Caveat">The caveat the comparison needs.</param>
public sealed record ValuationAssumptionPeer(
    string Symbol,
    string Metric,
    decimal Multiple,
    string Source,
    DateTime AsOf,
    string? Caveat);

/// <summary>
/// One version of the analyst's authored parameters as the client binds it (<c>WAVE-4.3</c>): the numbers, the author, the
/// reason, the version number and the content fingerprint.
/// </summary>
/// <param name="OpportunityId">The opportunity the set belongs to.</param>
/// <param name="Version">Version ordinal, starting at 1.</param>
/// <param name="Fingerprint">Digest of the authored content.</param>
/// <param name="Author">Principal that authored the version.</param>
/// <param name="AuthoredAt">Instant it was authored.</param>
/// <param name="Reason">Why it exists.</param>
/// <param name="HorizonYears">Projection horizon in years.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate.</param>
/// <param name="MarginOfSafety">Margin of safety.</param>
/// <param name="PreferredEquity">Authored preferred equity.</param>
/// <param name="Intangibles">Authored intangibles.</param>
/// <param name="PeerMultipleWeight">Weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">The three scenarios.</param>
/// <param name="Peers">The authored peer references.</param>
/// <param name="IsPlatformDefault">Whether the set is a provisional default the pass recorded (<c>DEC-198</c>).</param>
public sealed record ValuationAssumptionSet(
    Guid OpportunityId,
    int Version,
    string Fingerprint,
    string Author,
    DateTimeOffset AuthoredAt,
    string Reason,
    int HorizonYears,
    decimal TerminalGrowthRate,
    decimal MarginOfSafety,
    decimal PreferredEquity,
    decimal Intangibles,
    decimal PeerMultipleWeight,
    decimal DiscountedCashFlowWeight,
    decimal DividendDiscountWeight,
    IReadOnlyList<ValuationAssumptionScenario> Scenarios,
    IReadOnlyList<ValuationAssumptionPeer> Peers,
    bool IsPlatformDefault);

/// <summary>One version's audit line as the client binds it (<c>WAVE-4.3</c>).</summary>
/// <param name="Version">Version ordinal.</param>
/// <param name="Author">Principal that authored it.</param>
/// <param name="AuthoredAt">Instant it was authored.</param>
/// <param name="Reason">Why it exists.</param>
/// <param name="SupersededAt">Instant it stopped being current, or <c>null</c> while it is current.</param>
/// <param name="SupersededBy">Principal that replaced it, or <c>null</c> while it is current.</param>
/// <param name="Fingerprint">Digest of its content.</param>
/// <param name="IsCurrent">Whether this is the current version.</param>
/// <param name="IsPlatformDefault">Whether this version is a provisional default the pass recorded.</param>
public sealed record ValuationAssumptionVersion(
    int Version,
    string Author,
    DateTimeOffset AuthoredAt,
    string Reason,
    DateTimeOffset? SupersededAt,
    string? SupersededBy,
    string Fingerprint,
    bool IsCurrent,
    bool IsPlatformDefault);

/// <summary>
/// The assumption read as the client binds it (<c>WAVE-4.3</c>, <c>WI-0244</c>): the current set, every version's audit
/// line, and the sentence that names why there is none. The client derives no number here: the version and the fingerprint
/// it shows are the platform's, so a reader can always say which inputs a value came from.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Active">The current set, or <c>null</c> when none is recorded.</param>
/// <param name="Versions">Every version's audit line, oldest first.</param>
/// <param name="Absence">Why there is no current set, or <c>null</c> when there is one.</param>
/// <param name="Note">What the read is, and what it is not.</param>
public sealed record ValuationAssumptions(
    Guid OpportunityId,
    string Symbol,
    ValuationAssumptionSet? Active,
    IReadOnlyList<ValuationAssumptionVersion> Versions,
    string? Absence,
    string Note);
