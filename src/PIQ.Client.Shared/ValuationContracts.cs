namespace PIQ.Client.Shared;

/// <summary>
/// One method's reading in one scenario as the client binds it (<c>WAVE-4.7</c>, <c>WI-0252</c>): the method, its label, its
/// weight, its per-share value and the reason when it has none.
/// </summary>
/// <param name="Method">Method identifier.</param>
/// <param name="Label">What the value measured, in the method's own words.</param>
/// <param name="Weight">The authored weight the method carries; the floor carries zero.</param>
/// <param name="PerShareValue">The per-share value, or <c>null</c>.</param>
/// <param name="Absence">Why the method has no value, or <c>null</c>.</param>
public sealed record ValuationMethodReading(
    string Method,
    string Label,
    decimal Weight,
    decimal? PerShareValue,
    string? Absence);

/// <summary>One scenario of the recorded spectrum as the client binds it (<c>WAVE-4.7</c>, <c>WI-0252</c>).</summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Probability">The authored probability.</param>
/// <param name="Methods">Every method's reading, the floor last.</param>
/// <param name="Composite">The weighted composite, or <c>null</c>.</param>
/// <param name="MethodCount">How many methods it used.</param>
/// <param name="WeightedShare">The authored weight it used.</param>
/// <param name="Absence">Why the scenario has no composite, or <c>null</c>.</param>
public sealed record ValuationSpectrumScenario(
    string Kind,
    decimal Probability,
    IReadOnlyList<ValuationMethodReading> Methods,
    decimal? Composite,
    int MethodCount,
    decimal WeightedShare,
    string? Absence)
{
    /// <summary>Whether the scenario produced a composite.</summary>
    public bool IsAssessable => Composite is not null;
}

/// <summary>
/// The recorded assessment as the client binds it (<c>WAVE-4.5</c>, <c>WAVE-4.7</c>): the spectrum, its aggregates, the set it
/// named and the evidence fingerprint. The client derives no number here.
/// </summary>
/// <param name="AssessmentId">The row's identity.</param>
/// <param name="OpportunityId">The opportunity it describes.</param>
/// <param name="AssumptionSetId">The set it read.</param>
/// <param name="AssumptionSetVersion">That set's version.</param>
/// <param name="AssumptionSetFingerprint">Digest of that version's content.</param>
/// <param name="IsAssessable">Whether the spectrum produced a weighted value.</param>
/// <param name="BearComposite">The bear composite, or <c>null</c>.</param>
/// <param name="BaseComposite">The base composite, or <c>null</c>.</param>
/// <param name="BullComposite">The bull composite, or <c>null</c>.</param>
/// <param name="WeightedValue">The probability-weighted value, or <c>null</c>.</param>
/// <param name="ScenarioCount">How many scenarios the weighted value used.</param>
/// <param name="ProbabilityMass">The authored probability it used.</param>
/// <param name="Dispersion">The weighted standard deviation, or <c>null</c>.</param>
/// <param name="RangeLow">The lowest composite, or <c>null</c>.</param>
/// <param name="RangeHigh">The highest composite, or <c>null</c>.</param>
/// <param name="Disagreement">The base case's method spread, or <c>null</c>.</param>
/// <param name="DisagreementPercent">That spread as a percentage, or <c>null</c>.</param>
/// <param name="BaseMethodCount">How many methods the spread was measured over.</param>
/// <param name="FloorPerShare">The liquidation floor, or <c>null</c>.</param>
/// <param name="Scenarios">The per-method detail, one row per scenario.</param>
/// <param name="EvidenceFingerprint">Digest of the inputs the arithmetic read.</param>
/// <param name="Rationale">Why the assessment was recorded.</param>
/// <param name="Author">Principal that ran it.</param>
/// <param name="CalculatedAt">Instant it was recorded.</param>
public sealed record ValuationAssessment(
    Guid AssessmentId,
    Guid OpportunityId,
    Guid AssumptionSetId,
    int AssumptionSetVersion,
    string AssumptionSetFingerprint,
    bool IsAssessable,
    decimal? BearComposite,
    decimal? BaseComposite,
    decimal? BullComposite,
    decimal? WeightedValue,
    int ScenarioCount,
    decimal? ProbabilityMass,
    decimal? Dispersion,
    decimal? RangeLow,
    decimal? RangeHigh,
    decimal? Disagreement,
    decimal? DisagreementPercent,
    int BaseMethodCount,
    decimal? FloorPerShare,
    IReadOnlyList<ValuationSpectrumScenario> Scenarios,
    string EvidenceFingerprint,
    string Rationale,
    string Author,
    DateTimeOffset CalculatedAt);

/// <summary>One scenario's maximum price as the client binds it (<c>WAVE-4.6</c>, <c>WAVE-4.7</c>).</summary>
/// <param name="Kind">Which authored case this is.</param>
/// <param name="Composite">The recorded composite it multiplied.</param>
/// <param name="MaximumPrice">That composite less the authored margin.</param>
public sealed record ValuationScenarioMaximumPrice(string Kind, decimal Composite, decimal MaximumPrice);

/// <summary>
/// The buy arithmetic as the client binds it (<c>WAVE-4.6</c>, <c>DEC-185</c>): the maximum price at the weighted value and at
/// each scenario, the last close and the distance — served as a distance, with its direction as a word.
/// </summary>
/// <param name="IsAssessable">Whether a maximum price was computed.</param>
/// <param name="WeightedValue">The recorded weighted value, or <c>null</c>.</param>
/// <param name="MarginOfSafety">The authored margin, or <c>null</c>.</param>
/// <param name="MaximumPrice">The headline maximum price, or <c>null</c>.</param>
/// <param name="Scenarios">One maximum price per scenario.</param>
/// <param name="LastClose">The last recorded close, or <c>null</c>.</param>
/// <param name="LastSession">The session that close belongs to, or <c>null</c>.</param>
/// <param name="DistanceAmount">The maximum price less the close, or <c>null</c>.</param>
/// <param name="DistancePercent">That amount as a percentage of the close, or <c>null</c>.</param>
/// <param name="DistanceDirection">The direction as a word, or <c>null</c>.</param>
/// <param name="DistanceStatement">The sentence that labels it a distance.</param>
/// <param name="Guidance">The document's bands as text.</param>
/// <param name="Disclosure">The sentence every valuation answer carries.</param>
/// <param name="Basis">The set the margin came from.</param>
/// <param name="Note">What a maximum price is, and what it is not.</param>
/// <param name="Refusal">Why no maximum price was computed, or <c>null</c>.</param>
public sealed record ValuationMaximumPrice(
    bool IsAssessable,
    decimal? WeightedValue,
    decimal? MarginOfSafety,
    decimal? MaximumPrice,
    IReadOnlyList<ValuationScenarioMaximumPrice> Scenarios,
    decimal? LastClose,
    DateTime? LastSession,
    decimal? DistanceAmount,
    decimal? DistancePercent,
    string? DistanceDirection,
    string DistanceStatement,
    string Guidance,
    string Disclosure,
    string Basis,
    string Note,
    string? Refusal);

/// <summary>One cell of the discounted cash flow's sensitivity grid as the client binds it (<c>WAVE-4.7</c>, <c>WI-0290</c>).</summary>
/// <param name="DiscountDeltaBasisPoints">How far the discount rate moved, in basis points.</param>
/// <param name="TerminalGrowthDeltaBasisPoints">How far terminal growth moved, in basis points.</param>
/// <param name="DiscountRate">The rate this cell discounted at.</param>
/// <param name="TerminalGrowthRate">The terminal growth rate this cell used.</param>
/// <param name="PerShareValue">The cell's value, or <c>null</c>.</param>
/// <param name="ChangePercent">Its change against the base cell, or <c>null</c>.</param>
/// <param name="IsBaseCell">Whether this is the base cell.</param>
/// <param name="Absence">Why the cell has no finite value, or <c>null</c>.</param>
public sealed record ValuationSensitivityCell(
    int DiscountDeltaBasisPoints,
    int TerminalGrowthDeltaBasisPoints,
    decimal DiscountRate,
    decimal TerminalGrowthRate,
    decimal? PerShareValue,
    decimal? ChangePercent,
    bool IsBaseCell,
    string? Absence);

/// <summary>
/// The nine-cell grid as the client binds it (<c>WAVE-4.7</c>, <c>WI-0290</c>): derived on read from the record and the set
/// version the assessment named, never computed in the browser.
/// </summary>
/// <param name="Kind">Which scenario's grid this is.</param>
/// <param name="Cells">The nine cells, in discount-then-terminal order.</param>
/// <param name="AssessableCells">How many produced a value.</param>
/// <param name="BasePerShareValue">The base cell's value, or <c>null</c>.</param>
/// <param name="MinimumChangePercent">The most negative change, or <c>null</c>.</param>
/// <param name="MaximumChangePercent">The most positive change, or <c>null</c>.</param>
/// <param name="Note">What was measured, in the platform's words.</param>
/// <param name="Basis">The set version and facts it was derived from.</param>
/// <param name="Absence">Why there is no grid, or <c>null</c>.</param>
public sealed record ValuationSensitivity(
    string Kind,
    IReadOnlyList<ValuationSensitivityCell> Cells,
    int AssessableCells,
    decimal? BasePerShareValue,
    decimal? MinimumChangePercent,
    decimal? MaximumChangePercent,
    string Note,
    string Basis,
    string? Absence)
{
    /// <summary>Whether the grid holds any cell.</summary>
    public bool IsAssessable => Cells.Count > 0;
}

/// <summary>
/// The valuation read as the client binds it (<c>WAVE-4.7</c>, <c>WI-0252</c>): the recorded assessment, the buy arithmetic and
/// the sensitivity grid derived beside it, or the named absence — with the disclosure sentence on every answer.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Assessment">The latest recorded assessment, or <c>null</c>.</param>
/// <param name="Absence">Why none is recorded, or <c>null</c>.</param>
/// <param name="Note">What a recorded assessment is, and what it is not.</param>
/// <param name="MaximumPrice">The buy arithmetic, or <c>null</c>.</param>
/// <param name="Sensitivity">The nine-cell grid, or <c>null</c>.</param>
/// <param name="Disclosure">The sentence every valuation answer carries.</param>
public sealed record ValuationRead(
    Guid OpportunityId,
    string Symbol,
    ValuationAssessment? Assessment,
    string? Absence,
    string Note,
    ValuationMaximumPrice? MaximumPrice,
    ValuationSensitivity? Sensitivity,
    string Disclosure);

/// <summary>One rung of a recorded ladder as the client binds it (<c>WAVE-4.6</c>, <c>WAVE-4.7</c>).</summary>
/// <param name="AllocationPercent">The share of the plan the rung carries.</param>
/// <param name="Price">The absolute price level.</param>
/// <param name="DiscountPercent">The discount off the recorded weighted value it was authored as.</param>
public sealed record ValuationPlanTranche(decimal AllocationPercent, decimal Price, decimal DiscountPercent);

/// <summary>
/// The recorded staged plan as the client binds it (<c>WAVE-4.6</c>, <c>DEC-185</c>): a tranche ladder or an instalment
/// schedule, the inputs it named, and the statement that it is not an order.
/// </summary>
/// <param name="PlanId">The row's identity.</param>
/// <param name="OpportunityId">The opportunity it belongs to.</param>
/// <param name="AssessmentId">The assessment it was built from.</param>
/// <param name="AssumptionSetId">The set that assessment named.</param>
/// <param name="AssumptionSetVersion">That set's version.</param>
/// <param name="WeightedValue">The weighted value its discounts were taken from, or <c>null</c>.</param>
/// <param name="MarginOfSafety">The margin the assessment's set authored, or <c>null</c>.</param>
/// <param name="LastClose">The close at the instant it was recorded, or <c>null</c>.</param>
/// <param name="LastSession">The session that close belongs to, or <c>null</c>.</param>
/// <param name="Shape">Tranches or Instalments.</param>
/// <param name="Tranches">The ladder, empty for an instalment plan.</param>
/// <param name="InstalmentAmount">The instalment amount, or <c>null</c>.</param>
/// <param name="InstalmentCadence">The cadence, or <c>null</c>.</param>
/// <param name="InstalmentCount">The instalment count, or <c>null</c>.</param>
/// <param name="NotAnOrderStatement">The stored statement that the platform places no order.</param>
/// <param name="Rationale">Why the plan exists.</param>
/// <param name="Author">Principal that recorded it.</param>
/// <param name="RecordedAt">Instant it was recorded.</param>
/// <param name="Note">What a plan is, and what it is not.</param>
public sealed record ValuationPlan(
    Guid PlanId,
    Guid OpportunityId,
    Guid AssessmentId,
    Guid AssumptionSetId,
    int AssumptionSetVersion,
    decimal? WeightedValue,
    decimal? MarginOfSafety,
    decimal? LastClose,
    DateTime? LastSession,
    string Shape,
    IReadOnlyList<ValuationPlanTranche> Tranches,
    decimal? InstalmentAmount,
    string? InstalmentCadence,
    int? InstalmentCount,
    string NotAnOrderStatement,
    string Rationale,
    string Author,
    DateTimeOffset RecordedAt,
    string Note);

/// <summary>The plan read as the client binds it (<c>WAVE-4.7</c>): the latest plan or the named absence.</summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Plan">The latest plan, or <c>null</c>.</param>
/// <param name="Absence">Why none is recorded, or <c>null</c>.</param>
/// <param name="Note">What a plan is, and what it is not.</param>
public sealed record ValuationPlanRead(
    Guid OpportunityId,
    string Symbol,
    ValuationPlan? Plan,
    string? Absence,
    string Note);

/// <summary>One input the methods read, as the client binds it (<c>WAVE-4.1</c>): value, provenance and as-of date.</summary>
/// <param name="Name">The input's name.</param>
/// <param name="Kind">Where the fact comes from.</param>
/// <param name="Value">The value, or <c>null</c> when absent.</param>
/// <param name="AsOf">The period end or session it describes, or <c>null</c>.</param>
/// <param name="Status">recorded, derived or absent.</param>
/// <param name="Absence">Why it is absent, or <c>null</c>.</param>
/// <param name="Basis">How a derived input was produced, or <c>null</c>.</param>
public sealed record ValuationInput(
    string Name,
    string Kind,
    decimal? Value,
    DateTime? AsOf,
    string Status,
    string? Absence,
    string? Basis);

/// <summary>Whether one method can be evaluated, as the client binds it (<c>WAVE-4.1</c>).</summary>
/// <param name="Method">Method identifier.</param>
/// <param name="IsAssessable">Whether the record supports it.</param>
/// <param name="Reason">What it would read, or what the record lacks.</param>
public sealed record ValuationMethodCoverage(string Method, bool IsAssessable, string Reason);

/// <summary>
/// The inputs read as the client binds it (<c>WAVE-4.1</c>): every fact with its provenance or absence, for the panel's
/// provenance footer.
/// </summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Sector">Recorded sector.</param>
/// <param name="Basis">How the trailing-twelve-month figure was produced, or why not.</param>
/// <param name="Absence">Why no trailing-twelve-month figure exists, or <c>null</c>.</param>
/// <param name="PeriodsRead">Statement periods read.</param>
/// <param name="QuarterlyPeriods">How many are quarterly.</param>
/// <param name="LastPeriodEnd">End of the most recent period, or <c>null</c>.</param>
/// <param name="LastSession">Most recent session, or <c>null</c>.</param>
/// <param name="Inputs">Every input.</param>
/// <param name="Methods">One coverage row per method.</param>
/// <param name="Note">What this read is, and what it is not.</param>
public sealed record ValuationInputs(
    Guid OpportunityId,
    string Symbol,
    string Sector,
    string Basis,
    string? Absence,
    int PeriodsRead,
    int QuarterlyPeriods,
    DateTime? LastPeriodEnd,
    DateTime? LastSession,
    IReadOnlyList<ValuationInput> Inputs,
    IReadOnlyList<ValuationMethodCoverage> Methods,
    string Note);

/// <summary>
/// One assumption set as the client submits it (<c>WAVE-4.7</c>): the whole version, because the route replaces the set and
/// records a new version. Every value is the analyst's; the client posts what the form holds and derives nothing.
/// </summary>
/// <param name="HorizonYears">Projection horizon in years.</param>
/// <param name="TerminalGrowthRate">Terminal growth rate.</param>
/// <param name="MarginOfSafety">Margin of safety, strictly between 0 and 1.</param>
/// <param name="PreferredEquity">Preferred equity the asset floor deducts.</param>
/// <param name="Intangibles">Intangibles the asset floor deducts.</param>
/// <param name="PeerMultipleWeight">Weight of the peer-multiples method.</param>
/// <param name="DiscountedCashFlowWeight">Weight of the discounted-cash-flow method.</param>
/// <param name="DividendDiscountWeight">Weight of the dividend-discount method.</param>
/// <param name="Scenarios">The three scenarios.</param>
/// <param name="Peers">The authored peer references.</param>
/// <param name="Reason">Why the version exists.</param>
public sealed record ValuationAssumptionSubmission(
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
    string Reason);
