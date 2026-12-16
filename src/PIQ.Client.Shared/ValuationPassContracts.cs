namespace PIQ.Client.Shared;

/// <summary>One ticker a valuation pass would touch (<c>WAVE-6.8</c>, <c>WI-0335</c>).</summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="Readiness"><c>ready</c>, or the named reason the pass would skip it.</param>
public sealed record ValuationPassTargetModel(Guid OpportunityId, string Symbol, string Readiness);

/// <summary>What a valuation pass would do (<c>WAVE-6.8</c>): the scope, every ticker, and what each one is ready for.</summary>
/// <param name="GroupId">Group scoped to, or <c>null</c> for every tracked ticker.</param>
/// <param name="Scope">The scope in words.</param>
/// <param name="Targets">One entry per ticker, in symbol order.</param>
/// <param name="WithSet">How many already carry a set.</param>
/// <param name="NeedDefault">How many get a provisional default before they are assessed.</param>
/// <param name="Note">What the plan is.</param>
public sealed record ValuationPassPlanModel(
    Guid? GroupId,
    string Scope,
    IReadOnlyList<ValuationPassTargetModel> Targets,
    int WithSet,
    int NeedDefault,
    string Note);

/// <summary>One ticker as a completed pass reports it (<c>WAVE-6.8</c>).</summary>
/// <param name="Symbol">Ticker.</param>
/// <param name="Outcome"><c>assessed</c>, <c>skipped</c> or <c>failed</c>.</param>
/// <param name="Detail">What happened, or why nothing did.</param>
public sealed record ValuationPassItemModel(string Symbol, string Outcome, string Detail);

/// <summary>What a completed valuation pass did (<c>WAVE-6.8</c>).</summary>
/// <param name="GroupId">Group scoped to, or <c>null</c>.</param>
/// <param name="Scope">The scope in words.</param>
/// <param name="Assessed">Tickers whose assessment was recorded.</param>
/// <param name="Skipped">Tickers the pass could not assess.</param>
/// <param name="Failed">Tickers whose assessment threw.</param>
/// <param name="Items">One entry per ticker.</param>
/// <param name="Note">What the run did, in one sentence.</param>
public sealed record ValuationPassReportModel(
    Guid? GroupId,
    string Scope,
    int Assessed,
    int Skipped,
    int Failed,
    IReadOnlyList<ValuationPassItemModel> Items,
    string Note);
