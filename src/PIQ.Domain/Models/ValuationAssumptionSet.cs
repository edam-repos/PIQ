namespace PIQ.Domain.Models;

/// <summary>
/// The three scenarios a valuation is authored over (<c>WAVE-4.3</c>, PIQ 09 §4): <see cref="Bear"/>, <see cref="Base"/>
/// and <see cref="Bull"/>. Exactly one of each is required in a set, because the composite is a probability-weighted mean
/// over three named cases and a fourth case would have no place in it.
/// </summary>
public enum ValuationScenarioKind
{
    /// <summary>The pessimistic case.</summary>
    Bear = 0,

    /// <summary>The case the analyst expects.</summary>
    Base = 1,

    /// <summary>The optimistic case.</summary>
    Bull = 2,
}

/// <summary>
/// One version of the analyst's authored valuation parameters (<c>WAVE-4.3</c>, <c>WI-0243</c>, <c>DEC-179</c>): the
/// horizon, the terminal growth rate, the margin of safety, the two document-level terms the platform has no fact for
/// (preferred equity and intangibles), and the three method weights the composite multiplies by.
/// </summary>
/// <remarks>
/// <para>
/// <b>Authored, never inferred — except a marked provisional default.</b> PIQ 09's §4 table lists every one of these as "absent
/// by design — they are the analyst's, not the platform's". A set is a record of somebody's judgement, carrying who stated it,
/// when and why — not a setting (<c>D6</c>). Since <c>DEC-198</c> one exception exists: when no analyst set has been recorded, the
/// valuation pass may record a <b>provisional default</b> made of the form's starting values, marked
/// <see cref="IsPlatformDefault"/> and with a reason that says so; the analyst's set supersedes it like any other version.
/// </para>
/// <para>
/// <b>One version is current; earlier versions are readable for ever.</b> A replacement inserts version <c>N+1</c> and
/// stamps the previous row's <see cref="SupersededAt"/>/<see cref="SupersededBy"/>; nothing edits a recorded set and
/// nothing deletes one. "Which set is current" is derived (<see cref="SupersededAt"/> is null) rather than a second flag,
/// and the database enforces one current set per opportunity with a filtered unique index.
/// </para>
/// <para>
/// <b>The version is part of the answer.</b> An assessment records the set's identifier <em>and</em> its
/// <see cref="Version"/>, so a value can be traced to the inputs that produced it; <see cref="Fingerprint"/> names the
/// content, so two versions carrying identical numbers are recognisable as one opinion stated twice.
/// </para>
/// </remarks>
public class ValuationAssumptionSet
{
    /// <summary>Set identity.</summary>
    public Guid AssumptionSetId { get; set; }

    /// <summary>The opportunity the set belongs to.</summary>
    public Guid OpportunityId { get; set; }

    /// <summary>Version ordinal within the opportunity, starting at 1 and never reused.</summary>
    public int Version { get; set; }

    /// <summary>Principal that authored this version.</summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>Instant the version was authored (UTC).</summary>
    public DateTimeOffset AuthoredAt { get; set; }

    /// <summary>Why this version exists, in the author's words. Required on every version, including the first.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Whether this version is a provisional default the valuation pass recorded because no analyst set existed
    /// (<c>WAVE-6.14</c>, <c>WI-0341</c>, <c>DEC-198</c>). It is the form's starting values, marked so it is never mistaken
    /// for an analyst's judgement; an analyst's set supersedes it like any other version.
    /// </summary>
    public bool IsPlatformDefault { get; set; }

    /// <summary>Explicit projection horizon in years, between 1 and 15 (PIQ 09 §3.2).</summary>
    public int HorizonYears { get; set; }

    /// <summary>Terminal growth rate as a fraction (<c>0.025</c> is 2.5%), strictly below every scenario's discount rate.</summary>
    public decimal TerminalGrowthRate { get; set; }

    /// <summary>Margin of safety as a fraction of the composite, strictly between 0 and 1 (<c>DEC-185</c> point 7).</summary>
    public decimal MarginOfSafety { get; set; }

    /// <summary>Preferred equity the asset floor deducts, as an authored figure. Zero is a stated zero, not an absence.</summary>
    public decimal PreferredEquity { get; set; }

    /// <summary>Intangibles the asset floor deducts, as an authored figure. Zero is a stated zero, not an absence.</summary>
    public decimal Intangibles { get; set; }

    /// <summary>Weight the composite gives the peer-multiples method.</summary>
    public decimal PeerMultipleWeight { get; set; }

    /// <summary>Weight the composite gives the discounted-cash-flow method.</summary>
    public decimal DiscountedCashFlowWeight { get; set; }

    /// <summary>Weight the composite gives the dividend-discount method.</summary>
    public decimal DividendDiscountWeight { get; set; }

    /// <summary>Digest of the authored content, taken without a clock or a locale (<c>DEC-039</c>).</summary>
    public string Fingerprint { get; set; } = string.Empty;

    /// <summary>Instant this version stopped being current, or <c>null</c> while it is the current one (UTC).</summary>
    public DateTimeOffset? SupersededAt { get; set; }

    /// <summary>Principal that authored the version which superseded this one, or <c>null</c> while it is current.</summary>
    public string? SupersededBy { get; set; }

    /// <summary>The three authored scenarios.</summary>
    public ICollection<ValuationScenario> Scenarios { get; set; } = new List<ValuationScenario>();

    /// <summary>The authored peer references, which are part of this version of the set (<c>WI-0261</c>).</summary>
    public ICollection<ValuationPeerReference> Peers { get; set; } = new List<ValuationPeerReference>();
}

/// <summary>
/// One authored scenario of an assumption set (<c>WAVE-4.3</c>): its probability, the growth rate the discounted cash flow
/// projects, the discount rate every present value divides by, the peer multiple the multiples method applies, and the
/// dividend growth rate the dividend discount model compounds by.
/// </summary>
/// <remarks>
/// Every value is required. A scenario that omitted, say, its dividend growth rate would leave the dividend method with
/// no input at all, and a zero would be a claim the analyst never made (<c>DEC-042</c>).
/// </remarks>
public class ValuationScenario
{
    /// <summary>Scenario identity.</summary>
    public Guid ValuationScenarioId { get; set; }

    /// <summary>The set the scenario belongs to.</summary>
    public Guid AssumptionSetId { get; set; }

    /// <summary>Which of the three cases this row is.</summary>
    public ValuationScenarioKind Kind { get; set; }

    /// <summary>Probability of the scenario, in <c>(0, 1]</c>; the three sum to one within tolerance.</summary>
    public decimal Probability { get; set; }

    /// <summary>Growth rate the discounted cash flow projects over the horizon, as a fraction.</summary>
    public decimal GrowthRate { get; set; }

    /// <summary>Discount rate, as a fraction, strictly above the set's terminal growth rate.</summary>
    public decimal DiscountRate { get; set; }

    /// <summary>Peer multiple the multiples method applies in this scenario (a P/E or a P/FFO, as authored).</summary>
    public decimal PeerMultiple { get; set; }

    /// <summary>Dividend growth rate the dividend discount model compounds by, as a fraction.</summary>
    public decimal DividendGrowthRate { get; set; }
}

/// <summary>
/// One authored peer reference (<c>WAVE-4.3</c>, <c>WI-0261</c>): a company the analyst values the subject against,
/// which the platform may not track, with the multiple, its source, the date it was read, and the caveat the workbook
/// states in words.
/// </summary>
/// <remarks>
/// This is the answer to a measured limit: the cohort read can only see tracked opportunities, so the multiples method is
/// confined to the handful of tickers in the store. An authored reference names a peer the analyst actually uses —
/// MCD against YUM, QSR and WING — and carries its caveat ("Wingstop has higher growth; franchise mix differs"), because
/// a peer whose difference is not stated is a comparison pretending to be like-for-like.
/// </remarks>
public class ValuationPeerReference
{
    /// <summary>Reference identity.</summary>
    public Guid PeerReferenceId { get; set; }

    /// <summary>The set the reference belongs to.</summary>
    public Guid AssumptionSetId { get; set; }

    /// <summary>The peer's ticker symbol, as the analyst names it.</summary>
    public string Symbol { get; set; } = string.Empty;

    /// <summary>The multiple's metric: <c>P/E</c> or <c>P/FFO</c>.</summary>
    public string Metric { get; set; } = string.Empty;

    /// <summary>The multiple as authored; must be positive.</summary>
    public decimal Multiple { get; set; }

    /// <summary>Where the multiple was read from, named by the analyst.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>The date the multiple describes.</summary>
    public DateTime AsOf { get; set; }

    /// <summary>The caveat the comparison needs, in the analyst's words.</summary>
    public string? Caveat { get; set; }
}
