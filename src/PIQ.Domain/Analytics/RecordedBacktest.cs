namespace PIQ.Domain.Analytics;

/// <summary>
/// What the platform actually held when it evaluated a rule set (<c>WI-0128</c>, <c>DEC-104</c>): the recorded sessions,
/// the calendar span they cover and how many of them could carry a signal.
/// </summary>
/// <remarks>
/// This is the answer to the "10+ years" question, stated as a measurement rather than a promise. The platform evaluates
/// the <c>TradeBars</c> rows the connectors recorded; when that is 40 sessions over two months, the result says 40
/// sessions over two months and makes no ten-year claim. <see cref="EvaluatedSessions"/> is the number of sessions at
/// which both averages exist, which is where signals can be computed at all.
/// </remarks>
/// <param name="FirstRecordedSession">Oldest recorded session, or <c>null</c> when no bar is recorded.</param>
/// <param name="LastRecordedSession">Newest recorded session, or <c>null</c> when no bar is recorded.</param>
/// <param name="RecordedSessions">How many sessions are recorded for the opportunity.</param>
/// <param name="SpanDays">Calendar days from the first recorded session to the last; <c>0</c> for fewer than two sessions.</param>
/// <param name="EvaluatedSessions">Sessions carrying both averages, where a signal exists; <c>0</c> when the history is too short.</param>
public sealed record RecordedHistoryCoverage(
    DateTime? FirstRecordedSession,
    DateTime? LastRecordedSession,
    int RecordedSessions,
    int SpanDays,
    int EvaluatedSessions);

/// <summary>
/// One recorded round trip of the evaluated rule set (<c>WI-0129</c>, <c>DEC-105</c>).
/// </summary>
/// <remarks>
/// <para>
/// <b>No look-ahead.</b> A signal is read from the recorded close of <paramref name="EntrySignalSession"/> and executed at
/// the recorded <em>open of the next recorded session</em> (<paramref name="EntrySession"/>); the exit signal is read from
/// the close of <paramref name="ExitSignalSession"/> and executed the same way. No price in this record comes from a
/// session at or before the signal that produced it.
/// </para>
/// <para>
/// <b>An unexecuted trade is open, not assumed.</b> When the signal that would close a position falls on the last recorded
/// session there is no next session to execute in, so the trade is recorded as open: no exit price, no return, and it
/// never enters the closed-trade statistics. The platform does not mark it to the final close and call that a realised
/// result.
/// </para>
/// </remarks>
/// <param name="Sequence">One-based order in which the trades were executed.</param>
/// <param name="EntrySignalSession">Recorded session whose close produced the entry signal.</param>
/// <param name="EntrySession">Next recorded session, the one the entry executed on.</param>
/// <param name="EntryPrice">Recorded open of <paramref name="EntrySession"/>.</param>
/// <param name="ExitSignalSession">Recorded session whose close produced the exit signal; <c>null</c> while open.</param>
/// <param name="ExitSession">Recorded session the exit executed on; <c>null</c> while open.</param>
/// <param name="ExitPrice">Recorded open of <paramref name="ExitSession"/>; <c>null</c> while open.</param>
/// <param name="ReturnPercent">Recorded price move, percent, rounded to four places; <c>null</c> while open.</param>
/// <param name="IsOpen">Whether the trade was still open when the recorded window ended.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the four sessions and two prices the trade was read from.</param>
public sealed record BacktestTrade(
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
/// What the closed trades of one evaluated rule set did (<c>WI-0129</c>).
/// </summary>
/// <remarks>
/// <para>
/// The statistics are computed over <b>closed trades only</b>, in execution order, and every ratio names its base: a
/// win rate with no closed trade is <c>0</c>, not "100% of nothing". Open trades are counted separately and contribute
/// nothing here (<see cref="BacktestTrade.IsOpen"/>).
/// </para>
/// <para>
/// <b>The compounding assumption is stated, not hidden.</b> <see cref="CompoundedReturnPercent"/> and
/// <see cref="MaxDrawdownPercent"/> follow an equity path that puts the whole notional into one long position at a time
/// and compounds each closed trade's recorded price move. It is a replay of the rule set's own sequence, not a portfolio
/// simulation: no cost, no borrowing, no position size and no benchmark is modelled (<c>DEC-103</c>).
/// </para>
/// </remarks>
/// <param name="ClosedTrades">Trades that both entered and exited inside the recorded window.</param>
/// <param name="OpenTrades">Trades still open when the recorded window ended; excluded from every ratio below.</param>
/// <param name="WinningTrades">Closed trades with a positive recorded return.</param>
/// <param name="LosingTrades">Closed trades with a negative recorded return.</param>
/// <param name="FlatTrades">Closed trades with a recorded return of exactly zero.</param>
/// <param name="WinRatePercent">Winning trades as a percentage of closed trades, rounded to four places.</param>
/// <param name="MeanReturnPercent">Arithmetic mean of the closed trades' recorded returns.</param>
/// <param name="MedianReturnPercent">Median of the closed trades' recorded returns; <c>0</c> when nothing closed.</param>
/// <param name="CompoundedReturnPercent">The closed-trade equity path as one percentage, rounded to four places.</param>
/// <param name="MaxDrawdownPercent">Largest peak-to-trough fall of that equity path, percent, rounded to four places.</param>
public sealed record BacktestStatistics(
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
/// The recorded backtest the platform computes and serves (<c>WI-0129</c>): the rule set it evaluated, the history it
/// actually held, the trades that history supports, what they did and a digest of the whole result.
/// </summary>
/// <remarks>
/// <para>
/// A backtest is an <b>analytic the platform computes and records with its inputs</b>, never a number a screen produces
/// (<c>DEC-035</c>, <c>DEC-103</c>). Its inputs are the rule set and the recorded bars; both are in this result, and
/// <see cref="EvidenceFingerprint"/> digests them without a clock so the same rows reproduce the same fingerprint
/// tomorrow (<c>DEC-039</c>).
/// </para>
/// <para>
/// <b>It is not a prediction.</b> A result says what the rule set did over the recorded sessions; it says nothing about
/// what the security will do, and no field here is a target, a rating or a recommendation (<c>AGENTS.md</c> §1, §4).
/// </para>
/// </remarks>
/// <param name="OpportunityId">Canonical opportunity the bars belong to.</param>
/// <param name="Symbol">Ticker the bars are filed under.</param>
/// <param name="RuleSet">The rule set that was evaluated.</param>
/// <param name="Coverage">What the platform held and how much of it could carry a signal.</param>
/// <param name="Trades">The trades the recorded window supports, in execution order; open trades included and marked.</param>
/// <param name="Statistics">What the closed trades did; see its remarks for the compounding assumption.</param>
/// <param name="Note">Why the result is empty or short, or <c>null</c> when the window supported an evaluation.</param>
/// <param name="EvidenceFingerprint">SHA-256 digest of the rule set, the coverage and every trade.</param>
public sealed record RecordedBacktestResult(
    Guid OpportunityId,
    string Symbol,
    BacktestRuleSet RuleSet,
    RecordedHistoryCoverage Coverage,
    IReadOnlyList<BacktestTrade> Trades,
    BacktestStatistics Statistics,
    string? Note,
    string EvidenceFingerprint);
