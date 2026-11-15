using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// The seven dimensions of the Multi-Factor Opportunity Intelligence Framework (MOIF), as PIQ 01 and PIQ 03
/// define them: Market Structure, Security Strength, Technical Confirmation, Contract Quality, Risk/Reward
/// Analysis, Historical Analogue Analysis and Thesis Integrity (WI-0024).
/// </summary>
public enum MoifDimension
{
    /// <summary>Is the environment favourable? Timing within the recorded market context.</summary>
    MarketStructure = 0,

    /// <summary>Is the business strong? Reported profitability, growth, cash generation and valuation.</summary>
    SecurityStrength = 1,

    /// <summary>Is the market confirming the thesis? Trend, momentum and volume in the recorded price series.</summary>
    TechnicalConfirmation = 2,

    /// <summary>Is the instrument attractive? Premium, liquidity and greeks of the recorded option chain.</summary>
    ContractQuality = 3,

    /// <summary>Is the opportunity worthwhile? Recorded reward against recorded downside.</summary>
    RiskReward = 4,

    /// <summary>Has this worked before? How similar recorded setups resolved in the same price series.</summary>
    HistoricalAnalogue = 5,

    /// <summary>Are the assumptions still valid? Delegated to <see cref="ThesisHealthCalculator"/>.</summary>
    ThesisIntegrity = 6,
}

/// <summary>
/// One dimension's result: a normalised 0–100 sub-score together with the inputs it was derived from. A
/// dimension with no recorded evidence is <see cref="IsAvailable"/> <c>false</c> and carries no score at all —
/// zero evidence is not zero quality, and inventing a number for it is the narration the platform forbids
/// (<c>AGENTS.md</c> §2, §4).
/// </summary>
/// <param name="Dimension">Dimension the score belongs to.</param>
/// <param name="IsAvailable">Whether recorded evidence allowed the dimension to be scored.</param>
/// <param name="Score">Normalised sub-score 0–100; meaningless when <paramref name="IsAvailable"/> is <c>false</c>.</param>
/// <param name="Rationale">Explanation produced by the same function that produced the number.</param>
/// <param name="Evidence">The recorded inputs the score was derived from, one line each.</param>
public sealed record MoifSubScore(
    MoifDimension Dimension,
    bool IsAvailable,
    decimal Score,
    string Rationale,
    IReadOnlyList<string> Evidence)
{
    /// <summary>Creates the result of a dimension that the recorded evidence could not score.</summary>
    /// <param name="dimension">Dimension being reported.</param>
    /// <param name="reason">Why no score is derivable, naming the missing input.</param>
    /// <returns>A sub-score that carries no number.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="reason"/> is null.</exception>
    public static MoifSubScore Unavailable(MoifDimension dimension, string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);

        return new MoifSubScore(dimension, IsAvailable: false, Score: 0m, reason, []);
    }

    /// <summary>Creates the result of a scored dimension, clamped to the 0–100 band.</summary>
    /// <param name="dimension">Dimension being reported.</param>
    /// <param name="score">Weighted score before clamping.</param>
    /// <param name="rationale">Explanation of how the score was reached.</param>
    /// <param name="evidence">The inputs the score was derived from.</param>
    /// <returns>A scored sub-score.</returns>
    /// <exception cref="ArgumentNullException">A reference argument is null.</exception>
    public static MoifSubScore Available(
        MoifDimension dimension,
        decimal score,
        string rationale,
        IReadOnlyList<string> evidence)
    {
        ArgumentNullException.ThrowIfNull(rationale);
        ArgumentNullException.ThrowIfNull(evidence);

        return new MoifSubScore(dimension, IsAvailable: true, MoifScoring.Clamp(score), rationale, evidence);
    }
}

/// <summary>
/// The seven sub-scores of one evaluation, in dimension order. Sub-scores are deliberately not persisted in
/// seven columns: they are a derivable view of recorded evidence, and the composite they feed is what carries
/// the audit trail (DEC-036).
/// </summary>
/// <param name="MarketStructure">Market Structure sub-score.</param>
/// <param name="SecurityStrength">Security Strength sub-score.</param>
/// <param name="TechnicalConfirmation">Technical Confirmation sub-score.</param>
/// <param name="ContractQuality">Contract Quality sub-score.</param>
/// <param name="RiskReward">Risk/Reward sub-score.</param>
/// <param name="HistoricalAnalogue">Historical Analogue sub-score.</param>
/// <param name="ThesisIntegrity">Thesis Integrity sub-score.</param>
public sealed record MoifScorecard(
    MoifSubScore MarketStructure,
    MoifSubScore SecurityStrength,
    MoifSubScore TechnicalConfirmation,
    MoifSubScore ContractQuality,
    MoifSubScore RiskReward,
    MoifSubScore HistoricalAnalogue,
    MoifSubScore ThesisIntegrity)
{
    /// <summary>The seven sub-scores in dimension order.</summary>
    public IReadOnlyList<MoifSubScore> All =>
        [MarketStructure, SecurityStrength, TechnicalConfirmation, ContractQuality, RiskReward, HistoricalAnalogue, ThesisIntegrity];

    /// <summary>How many dimensions the recorded evidence could score.</summary>
    public int AvailableCount => All.Count(subScore => subScore.IsAvailable);

    /// <summary>Looks a dimension up by its identity.</summary>
    /// <param name="dimension">Dimension to read.</param>
    /// <returns>That dimension's sub-score.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The dimension is not one of the seven.</exception>
    public MoifSubScore this[MoifDimension dimension] => dimension switch
    {
        MoifDimension.MarketStructure => MarketStructure,
        MoifDimension.SecurityStrength => SecurityStrength,
        MoifDimension.TechnicalConfirmation => TechnicalConfirmation,
        MoifDimension.ContractQuality => ContractQuality,
        MoifDimension.RiskReward => RiskReward,
        MoifDimension.HistoricalAnalogue => HistoricalAnalogue,
        MoifDimension.ThesisIntegrity => ThesisIntegrity,
        _ => throw new ArgumentOutOfRangeException(nameof(dimension), dimension, "Not a MOIF dimension."),
    };
}

/// <summary>
/// Everything the seven dimensions may read, loaded once from the system of record. The context is a snapshot
/// of recorded facts taken at <see cref="AsOf"/>: no dimension may reach for a provider, a clock or a database.
/// </summary>
public sealed record MoifScoringContext
{
    /// <summary>Instant the evaluation is made, used to age contracts and events (UTC).</summary>
    public required DateTime AsOf { get; init; }

    /// <summary>Latest recorded market snapshot, when one was collected.</summary>
    public MarketStatistics? Market { get; init; }

    /// <summary>Recorded daily bars, in any order.</summary>
    public IReadOnlyList<TradeBar> Bars { get; init; } = [];

    /// <summary>Recorded option contracts, in any order.</summary>
    public IReadOnlyList<OptionContract> Contracts { get; init; } = [];

    /// <summary>Reported financial periods, in any order.</summary>
    public IReadOnlyList<FinancialPeriod> Financials { get; init; } = [];

    /// <summary>Recorded corporate, industry and macro events.</summary>
    public IReadOnlyList<CorporateEvent> Events { get; init; } = [];

    /// <summary>Recorded news items.</summary>
    public IReadOnlyList<NewsItem> News { get; init; } = [];

    /// <summary>Recorded performance attribution history, oldest first.</summary>
    public IReadOnlyList<PerformanceRecord> Performance { get; init; } = [];

    /// <summary>Recorded expectations, which are evidence for confidence but are not facts about the outcome.</summary>
    public IReadOnlyList<ExpectationRecord> Expectations { get; init; } = [];

    /// <summary>The living thesis, with its assumptions, when the opportunity has one.</summary>
    public InvestmentThesis? Thesis { get; init; }

    /// <summary>Number of knowledge artifacts attached to the opportunity.</summary>
    public int KnowledgeArtifactCount { get; init; }

    /// <summary>
    /// The price the evaluation treats as "current": the close of the latest recorded bar, falling back to the
    /// previous close of the market snapshot. <see cref="MarketStatistics"/> carries no quote instant (WI-0071),
    /// so the recorded close is the only price the platform can honestly call current (DEC-038).
    /// </summary>
    public decimal? LastRecordedPrice =>
        Bars.Count > 0
            ? Bars.OrderByDescending(bar => bar.TradingDate).First().Close
            : Market?.PreviousClose;

    /// <summary>Recorded bars ordered oldest first, which is the order every series rule needs.</summary>
    public IReadOnlyList<TradeBar> OrderedBars =>
        Bars.OrderBy(bar => bar.TradingDate).ToArray();

    /// <summary>Reported periods ordered oldest first.</summary>
    public IReadOnlyList<FinancialPeriod> OrderedFinancials =>
        Financials.OrderBy(period => period.PeriodEndDate).ToArray();
}
