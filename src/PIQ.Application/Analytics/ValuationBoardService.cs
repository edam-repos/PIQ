using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Application.Analytics;

/// <summary>
/// One cell of the valuation board (<c>WAVE-4.11</c>, <c>WI-0262</c>): a number, or the named absence that stands in its place.
/// </summary>
/// <param name="Value">The served value, or <c>null</c> when the platform cannot serve one.</param>
/// <param name="Absence">Why there is no value, or <c>null</c> when there is one.</param>
public sealed record BoardCell(decimal? Value, string? Absence)
{
    /// <summary>Whether the cell carries a number.</summary>
    public bool IsPresent => Value is not null;

    /// <summary>A cell carrying the value, rounded to four decimals, or the absence.</summary>
    /// <param name="value">The value, or <c>null</c>.</param>
    /// <param name="absence">Why it is absent.</param>
    /// <returns>The cell.</returns>
    public static BoardCell Of(decimal? value, string absence) =>
        value is { } number ? new(Math.Round(number, 4, MidpointRounding.AwayFromZero), null) : new(null, absence);
}

/// <summary>One recorded tranche tier as the board shows it (<c>WAVE-4.11</c>): the discount, its price and its allocation.</summary>
/// <param name="DiscountPercent">The authored discount off the weighted value.</param>
/// <param name="Price">The absolute price level, or the absence.</param>
/// <param name="AllocationPercent">The share of the plan this tier carries.</param>
public sealed record ValuationBoardTier(
    decimal DiscountPercent,
    BoardCell Price,
    BoardCell AllocationPercent);

/// <summary>The technical context beside a row (<c>WAVE-4.11</c>, <c>D11</c>): context, never a signal.</summary>
/// <param name="DistanceFromMa50">The close's distance from the 50-session mean, as a percentage, or the absence.</param>
/// <param name="DistanceFromMa200">The close's distance from the 200-session mean, as a percentage, or the absence.</param>
/// <param name="Rsi14">The 14-session relative strength index, or the absence.</param>
/// <param name="PatternState">The cup-and-handle state, or <c>null</c> when no series was read.</param>
public sealed record ValuationBoardTechnical(
    BoardCell DistanceFromMa50,
    BoardCell DistanceFromMa200,
    BoardCell Rsi14,
    string? PatternState);

/// <summary>
/// One row of the valuation board (<c>WAVE-4.11</c>, <c>WI-0262</c>): the workbook's columns in its order, each a number or its
/// named absence, plus the technical context and the recorded tiers.
/// </summary>
/// <param name="OpportunityId">Canonical opportunity identifier.</param>
/// <param name="Symbol">Ticker.</param>
/// <param name="CompanyName">Registered company name.</param>
/// <param name="ReferenceClose">The last recorded close.</param>
/// <param name="OwnMultiple">The company's own price/earnings multiple.</param>
/// <param name="PeerMedian">The peer cohort's median multiple.</param>
/// <param name="PeerMedianCount">How many peers the median used.</param>
/// <param name="PeerValue">The peer-multiples value per share.</param>
/// <param name="DiscountedCashFlowValue">The discounted cash flow per share.</param>
/// <param name="DividendDiscountValue">The dividend discount per share.</param>
/// <param name="AssetFloor">The liquidation floor per share.</param>
/// <param name="BearComposite">The bear composite.</param>
/// <param name="BaseComposite">The base composite.</param>
/// <param name="BullComposite">The bull composite.</param>
/// <param name="WeightedValue">The probability-weighted value.</param>
/// <param name="MarginOfSafety">The authored margin.</param>
/// <param name="MaximumEntry">`weighted × (1 − margin)`.</param>
/// <param name="RequiredPriceChange">`maximum ÷ close − 1`, as a percentage.</param>
/// <param name="Technical">The technical context.</param>
/// <param name="Tiers">The recorded tiers, empty when no plan is recorded.</param>
/// <param name="Absence">Why the valuation block is absent, or <c>null</c>.</param>
/// <param name="Review">The platform's review sentence when the authored set is malformed, or <c>null</c>.</param>
/// <param name="IsPlatformDefault">
/// Whether the row's values rest on a provisional default the pass recorded (<c>WAVE-6.14</c>, <c>DEC-198</c>), so a reader can see
/// they are the form's starting values and not an analyst's judgement.
/// </param>
public sealed record ValuationBoardRow(
    Guid OpportunityId,
    string Symbol,
    string CompanyName,
    BoardCell ReferenceClose,
    BoardCell OwnMultiple,
    BoardCell PeerMedian,
    int? PeerMedianCount,
    BoardCell PeerValue,
    BoardCell DiscountedCashFlowValue,
    BoardCell DividendDiscountValue,
    BoardCell AssetFloor,
    BoardCell BearComposite,
    BoardCell BaseComposite,
    BoardCell BullComposite,
    BoardCell WeightedValue,
    BoardCell MarginOfSafety,
    BoardCell MaximumEntry,
    BoardCell RequiredPriceChange,
    ValuationBoardTechnical Technical,
    IReadOnlyList<ValuationBoardTier> Tiers,
    string? Absence,
    string? Review,
    bool IsPlatformDefault);

/// <summary>
/// The valuation board read (<c>WAVE-4.11</c>, <c>WI-0262</c>): one row per tracked ticker in one payload.
/// </summary>
/// <param name="Rows">The rows, one per tracked ticker.</param>
/// <param name="Basis">What the board read, and what it did not.</param>
/// <param name="Note">What the board is, and what it is not.</param>
/// <param name="ReadAt">When the read happened.</param>
public sealed record ValuationBoardRead(
    IReadOnlyList<ValuationBoardRow> Rows,
    string Basis,
    string Note,
    DateTimeOffset ReadAt);

/// <summary>Reads the cross-company valuation board (<c>WAVE-4.11</c>, <c>WI-0262</c>).</summary>
public interface IValuationBoardService
{
    /// <summary>Reads one row per tracked ticker.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The board.</returns>
    Task<ValuationBoardRead> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The board (<c>WAVE-4.11</c>, <c>WI-0262</c>): every tracked ticker's recorded valuation on one line, with each cell a number
/// or its named absence. It reads what the platform already recorded — no provider, no recomputation of a recorded value, and
/// the two derived cells the workbook states (`maximum × (1 − margin)` and `maximum ÷ close − 1`) are computed here, on the
/// platform, and labelled.
/// </summary>
public sealed class ValuationBoardService : IValuationBoardService
{
    /// <summary>What the board is, and what it is not.</summary>
    public const string BoardNote =
        "The board is one row per tracked ticker, built from the recorded assessments, sets and plans: every cell is a number " +
        "the platform recorded or an absence it names, the two derived cells are the workbook's own arithmetic stated as such, " +
        "and the technical column is context — the platform recommends nothing. A row marked default rests on a provisional " +
        "default the pass recorded because no analyst set existed; the analyst's own set supersedes it. Rows the platform does not show — the " +
        "fixture prefix SMOKE-*, a symbol that never resolved to an exchange such as UNKNOWN — are not rows here.";

    /// <summary>Sessions read for the technical context: enough for a 200-session mean and a 14-session index.</summary>
    public const int TechnicalSessions = 260;

    /// <summary>Longest moving average the board's technical context reports.</summary>
    public const int LongestAverage = 200;

    private readonly SqlServerDbContext _db;
    private readonly IOpportunityQueryService _opportunities;
    private readonly IValuationInputService _valuation;
    private readonly IOpportunityBarRepository _bars;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="db">System of record, for the recorded assessments, sets and plans.</param>
    /// <param name="opportunities">The tracked-ticker read.</param>
    /// <param name="valuation">The record's aggregates and the cohort read.</param>
    /// <param name="bars">The recorded sessions, for the technical context.</param>
    /// <param name="timeProvider">Clock for the read instant.</param>
    public ValuationBoardService(
        SqlServerDbContext db,
        IOpportunityQueryService opportunities,
        IValuationInputService valuation,
        IOpportunityBarRepository bars,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(valuation);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _db = db;
        _opportunities = opportunities;
        _valuation = valuation;
        _bars = bars;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ValuationBoardRead> GetAsync(CancellationToken cancellationToken = default)
    {
        var page = await _opportunities
            .ListAsync(new OpportunityQueryFilter(Take: OpportunityQueryFilter.MaxTake), cancellationToken)
            .ConfigureAwait(false);

        var summaries = page.Items.ToArray();
        var ids = summaries.Select(summary => summary.OpportunityId).ToArray();

        var assessments = await _db.ValuationAssessments
            .AsNoTracking()
            .Where(assessment => ids.Contains(assessment.OpportunityId))
            .OrderByDescending(assessment => assessment.CalculatedAt)
            .ThenByDescending(assessment => assessment.AssessmentId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Every version is read, not only the current one: the row's values come from an assessment that names the set it used, and
        // that set may since have been superseded (WAVE-6.14). The current set is the one with no superseded instant.
        var sets = await _db.ValuationAssumptionSets
            .AsNoTracking()
            .Include(set => set.Scenarios)
            .Where(set => ids.Contains(set.OpportunityId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var plans = await _db.ValuationExecutionPlans
            .AsNoTracking()
            .Where(plan => ids.Contains(plan.OpportunityId))
            .OrderByDescending(plan => plan.RecordedAt)
            .ThenByDescending(plan => plan.PlanId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var rows = new List<ValuationBoardRow>(summaries.Length);

        foreach (var summary in summaries)
        {
            rows.Add(await RowAsync(summary, assessments, sets, plans, cancellationToken).ConfigureAwait(false));
        }

        return new(
            rows,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{rows.Count} tracked ticker(s), each read from its latest recorded assessment, its current authored set, its latest plan and its recorded sessions. A cell the platform cannot serve carries the absence beside it rather than a zero."),
            BoardNote,
            _timeProvider.GetUtcNow());
    }

    private async Task<ValuationBoardRow> RowAsync(
        OpportunitySummaryModel summary,
        IReadOnlyList<PIQ.Domain.Models.ValuationAssessment> assessments,
        IReadOnlyList<PIQ.Domain.Models.ValuationAssumptionSet> sets,
        IReadOnlyList<PIQ.Domain.Models.ValuationExecutionPlan> plans,
        CancellationToken cancellationToken)
    {
        var assessment = assessments.FirstOrDefault(row => row.OpportunityId == summary.OpportunityId);
        var set = sets.FirstOrDefault(row => row.OpportunityId == summary.OpportunityId && row.SupersededAt == null);
        var assessmentSet = assessment is null
            ? null
            : sets.FirstOrDefault(row => row.AssumptionSetId == assessment.AssumptionSetId);
        var plan = plans.FirstOrDefault(row => row.OpportunityId == summary.OpportunityId);

        var (aggregates, _) = await _valuation
            .ReadAggregatesAsync(summary.OpportunityId, summary.Symbol, cancellationToken)
            .ConfigureAwait(false);

        var series = await _bars
            .ReadRecentAsync(summary.OpportunityId, TechnicalSessions, cancellationToken)
            .ConfigureAwait(false);

        var closes = series?.Bars.Select(bar => bar.Close).ToArray() ?? [];
        var close = aggregates.LastClose;
        var technical = Technical(closes, close, series);

        var review = Review(set);
        var usable = assessment is not null && review is null;

        var bear = usable ? assessment!.BearComposite : null;
        var baseComposite = usable ? assessment!.BaseComposite : null;
        var bull = usable ? assessment!.BullComposite : null;
        var weighted = usable ? assessment!.WeightedValue : null;
        var margin = set?.MarginOfSafety;

        var maximum = weighted is { } value && margin is { } authored
            ? value * (1m - authored)
            : (decimal?)null;

        var requiredChange = maximum is { } entry && close is > 0m
            ? (entry / close.Value * 100m) - 100m
            : (decimal?)null;

        IReadOnlyList<ValuationMethodReading> baseMethods = assessment is null
            ? []
            : StoredSpectrum.Deserialize(assessment.SpectrumJson)
                .FirstOrDefault(scenario => scenario.Kind == PIQ.Domain.Models.ValuationScenarioKind.Base)
                ?.Methods ?? [];

        var peers = await _valuation
            .GetCohortAsync(summary.OpportunityId, null, cancellationToken)
            .ConfigureAwait(false);

        var tiers = plan is null
            ? []
            : StoredPlanTranches.Deserialize(plan.TranchesJson)
                .Select(tranche => new ValuationBoardTier(
                    tranche.DiscountPercent,
                    BoardCell.Of(tranche.Price, "the recorded rung carries no price"),
                    BoardCell.Of(tranche.AllocationPercent, "the recorded rung carries no allocation")))
                .ToArray();

        return new(
            summary.OpportunityId,
            summary.Symbol,
            summary.CompanyName,
            BoardCell.Of(close, "No daily bar is recorded for this ticker."),
            BoardCell.Of(
                close is > 0m && aggregates.Eps is > 0m ? close / aggregates.Eps : null,
                "The trailing-twelve-month earnings per share is absent or not positive, so the multiple is undefined rather than zero."),
            BoardCell.Of(peers?.Pe.Median, peers?.Pe.Reason ?? "No peer median is served for this cohort."),
            peers is { Pe.IsAssessable: true } ? peers.Pe.Count : null,
            Value(baseMethods, ValuationMethods.PeerMultiples),
            Value(baseMethods, ValuationMethods.DiscountedCashFlow),
            Value(baseMethods, ValuationMethods.DividendDiscount),
            BoardCell.Of(usable ? assessment!.FloorPerShare : null, "No recorded assessment carries a liquidation floor."),
            BoardCell.Of(bear, AbsenceOf(assessment, review)),
            BoardCell.Of(baseComposite, AbsenceOf(assessment, review)),
            BoardCell.Of(bull, AbsenceOf(assessment, review)),
            BoardCell.Of(weighted, AbsenceOf(assessment, review)),
            BoardCell.Of(margin, set is null
                ? "No assumption set is recorded, so no margin was authored."
                : "The set carries no margin."),
            BoardCell.Of(maximum, weighted is null
                ? "The maximum entry price needs a recorded weighted value."
                : "The maximum entry price needs an authored margin."),
            BoardCell.Of(requiredChange, maximum is null
                ? "The required price change needs a maximum entry price."
                : "The required price change needs a recorded close."),
            technical,
            tiers,
            assessment is null
                ? "No assessment is recorded for this ticker; an account holding Analytics.Execute records one."
                : review,
            review,
            (assessmentSet ?? set)?.IsPlatformDefault ?? false);
    }

    private static string AbsenceOf(PIQ.Domain.Models.ValuationAssessment? assessment, string? review) =>
        review ?? (assessment is null
            ? "No assessment is recorded for this ticker."
            : "The recorded assessment carries no value in this scenario.");

    private static BoardCell Value(IReadOnlyList<ValuationMethodReading> methods, string method)
    {
        var reading = methods.FirstOrDefault(row => row.Method == method);

        return BoardCell.Of(
            reading?.PerShareValue,
            reading?.Absence ?? "The base case carries no reading for this method.");
    }

    /// <summary>
    /// The platform's review sentence when the authored set cannot produce a weighted value (<c>WI-0262</c>): the sums are named,
    /// as the sample workbook's own "Review" row does.
    /// </summary>
    private static string? Review(PIQ.Domain.Models.ValuationAssumptionSet? set)
    {
        if (set is null)
        {
            return null;
        }

        var weights = set.PeerMultipleWeight + set.DiscountedCashFlowWeight + set.DividendDiscountWeight;
        var scenarios = set.Scenarios.Sum(scenario => scenario.Probability);
        var tolerance = ValuationAssumptionRules.SumTolerance;

        if (Math.Abs(weights - 1m) > tolerance || Math.Abs(scenarios - 1m) > tolerance)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"Review: the authored method weights sum to {weights:0.####} and the probabilities to {scenarios:0.####}, not 1 each — the valuation is not computed from a contract nobody signed.");
        }

        return null;
    }

    private static ValuationBoardTechnical Technical(
        IReadOnlyList<decimal> closes,
        decimal? close,
        RecordedBarSeries? series)
    {
        var ma50 = closes.Count >= 50 ? closes.Skip(closes.Count - 50).Average() : (decimal?)null;
        var ma200 = closes.Count >= LongestAverage
            ? closes.Skip(closes.Count - LongestAverage).Average()
            : (decimal?)null;

        return new(
            BoardCell.Of(
                close is { } price && ma50 is { } average50 && average50 > 0m ? (price / average50 * 100m) - 100m : null,
                "The 50-session mean needs 50 recorded sessions and a recorded close."),
            BoardCell.Of(
                close is { } latest && ma200 is { } average200 && average200 > 0m ? (latest / average200 * 100m) - 100m : null,
                "The 200-session mean needs 200 recorded sessions and a recorded close."),
            BoardCell.Of(
                RelativeStrengthIndexCalculator.Compute(closes),
                "The 14-session index needs more than 14 recorded closes."),
            series is { Bars.Count: > 0 } ? Pattern(series) : null);
    }

    private static string Pattern(RecordedBarSeries series) =>
        CupAndHandleDetector.Compute(
            series.Bars
                .Select(bar => new CupAndHandleBar(bar.TradingDate, bar.High, bar.Low, bar.Close, bar.Volume))
                .ToArray(),
            CupAndHandleRuleSet.CreateDefault()).State;
}
