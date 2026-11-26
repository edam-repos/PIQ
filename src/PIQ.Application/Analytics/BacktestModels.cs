namespace PIQ.Application.Analytics;

/// <summary>
/// The rule set a served backtest evaluated (<c>WI-0128</c>): the two windows, their label and the number of recorded
/// sessions the slower one needs.
/// </summary>
/// <param name="FastWindow">Recorded sessions the faster average spans.</param>
/// <param name="SlowWindow">Recorded sessions the slower average spans.</param>
/// <param name="Label">How the platform names the rule set.</param>
/// <param name="MinimumSessions">Recorded sessions the rule set needs before a signal exists.</param>
public sealed record BacktestRuleSetModel(
    int FastWindow,
    int SlowWindow,
    string Label,
    int MinimumSessions);

/// <summary>
/// What the platform held when it evaluated a rule set (<c>WI-0128</c>): the recorded window, its calendar span and the
/// sessions that could carry a signal.
/// </summary>
/// <param name="FirstRecordedSession">Oldest recorded session, or <c>null</c> when no bar is recorded.</param>
/// <param name="LastRecordedSession">Newest recorded session, or <c>null</c> when no bar is recorded.</param>
/// <param name="RecordedSessions">Sessions recorded for the opportunity.</param>
/// <param name="SpanDays">Calendar days from the first recorded session to the last.</param>
/// <param name="EvaluatedSessions">Sessions carrying both averages, where a signal exists.</param>
public sealed record BacktestCoverageModel(
    DateTime? FirstRecordedSession,
    DateTime? LastRecordedSession,
    int RecordedSessions,
    int SpanDays,
    int EvaluatedSessions);

/// <summary>
/// One recorded round trip of the evaluated rule set as the API serves it (<c>WI-0129</c>): the signal and the session it
/// executed on, both prices, and whether the trade was still open when the window ended.
/// </summary>
/// <param name="Sequence">One-based execution order.</param>
/// <param name="EntrySignalSession">Recorded session whose close produced the entry signal.</param>
/// <param name="EntrySession">Next recorded session, where the entry executed.</param>
/// <param name="EntryPrice">Recorded open of the entry session.</param>
/// <param name="ExitSignalSession">Recorded session whose close produced the exit signal; <c>null</c> while open.</param>
/// <param name="ExitSession">Recorded session where the exit executed; <c>null</c> while open.</param>
/// <param name="ExitPrice">Recorded open of the exit session; <c>null</c> while open.</param>
/// <param name="ReturnPercent">Recorded price move, percent; <c>null</c> while open.</param>
/// <param name="IsOpen">Whether the trade was still open when the recorded window ended.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the sessions and prices the trade was read from.</param>
public sealed record BacktestTradeModel(
    int Sequence,
    DateTime EntrySignalSession,
    DateTime EntrySession,
    decimal EntryPrice,
    DateTime? ExitSignalSession,
    DateTime? ExitSession,
    decimal? ExitPrice,
    decimal? ReturnPercent,
    bool IsOpen,
    string EvidenceFingerprint);

/// <summary>
/// What a served backtest's closed trades did (<c>WI-0129</c>). Open trades are counted and excluded from every ratio.
/// </summary>
/// <param name="ClosedTrades">Trades that entered and exited inside the recorded window.</param>
/// <param name="OpenTrades">Trades still open when the window ended.</param>
/// <param name="WinningTrades">Closed trades with a positive return.</param>
/// <param name="LosingTrades">Closed trades with a negative return.</param>
/// <param name="FlatTrades">Closed trades with a return of exactly zero.</param>
/// <param name="WinRatePercent">Winning trades as a percentage of closed trades.</param>
/// <param name="MeanReturnPercent">Arithmetic mean of the closed returns.</param>
/// <param name="MedianReturnPercent">Median of the closed returns.</param>
/// <param name="CompoundedReturnPercent">The closed-trade equity path as one percentage.</param>
/// <param name="MaxDrawdownPercent">Largest peak-to-trough fall of that path.</param>
public sealed record BacktestStatisticsModel(
    int ClosedTrades,
    int OpenTrades,
    int WinningTrades,
    int LosingTrades,
    int FlatTrades,
    decimal WinRatePercent,
    decimal MeanReturnPercent,
    decimal MedianReturnPercent,
    decimal CompoundedReturnPercent,
    decimal MaxDrawdownPercent);

/// <summary>
/// The recorded backtest of one opportunity as the API serves it (<c>WI-0129</c>, <c>WI-0130</c>): the rule set, the
/// coverage, the trades, what they did and the digest of the whole result.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker the bars are filed under.</param>
/// <param name="RuleSet">The rule set that was evaluated.</param>
/// <param name="Coverage">What the platform held and how much of it could carry a signal.</param>
/// <param name="Trades">The trades the recorded window supports, in execution order; open trades included and marked.</param>
/// <param name="Statistics">What the closed trades did.</param>
/// <param name="Note">Why the result is empty, short or bounded, or <c>null</c> when the whole recorded window was evaluated.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the rule set, the coverage and every trade.</param>
public sealed record OpportunityBacktestModel(
    Guid OpportunityId,
    string Symbol,
    BacktestRuleSetModel RuleSet,
    BacktestCoverageModel Coverage,
    IReadOnlyList<BacktestTradeModel> Trades,
    BacktestStatisticsModel Statistics,
    string? Note,
    string EvidenceFingerprint);
