using Microsoft.Extensions.Configuration;
using PIQ.Application.Financials;
using PIQ.Application.Opportunities;
using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;

namespace PIQ.Application.Analytics;

/// <summary>
/// The read that says what the record holds for a valuation, and the peer cohort the multiples need (<c>WAVE-4.1</c>,
/// PIQ 09 §3.1–3.2).
/// </summary>
public interface IValuationInputService
{
    /// <summary>Reads every input a method reads for one opportunity, with its provenance or its absence.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The coverage view, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationInputsModel?> GetInputsAsync(Guid opportunityId, CancellationToken cancellationToken = default);

    /// <summary>Reads the sector cohort of the tracked opportunities and the medians it supports.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="peers">
    /// Opportunity identifiers the caller names as the cohort, when it does. An explicit cohort overrides the recorded
    /// sector, because a five-ticker record cannot always reach three peers inside one sector.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The cohort view, or <c>null</c> when no opportunity holds that identifier.</returns>
    Task<ValuationCohortModel?> GetCohortAsync(
        Guid opportunityId,
        IReadOnlyList<Guid>? peers = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes the aggregates and the per-method coverage of one opportunity, for the callers that serve them.
    /// </summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The aggregates and one coverage row per method; the aggregates are empty when nothing is recorded.</returns>
    Task<(ValuationAggregates Aggregates, IReadOnlyList<ValuationMethodCoverage> Coverage)> ReadAggregatesAsync(
        Guid opportunityId,
        string? symbol = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Projects the recorded statements, bars and identity of one opportunity onto PIQ 09's inputs (<c>WAVE-4.1</c>). It reads
/// only recorded facts — no provider is called and no parameter is chosen — and it states an absence rather than a zero
/// for everything the record does not carry (<c>DEC-042</c>).
/// </summary>
public sealed class ValuationInputService : IValuationInputService
{
    /// <summary>
    /// Sessions read for the price and the dividend window. A trailing twelve months is about 250 sessions; the read
    /// takes more so a holiday-heavy year still reaches back a full year.
    /// </summary>
    public const int BarReadSize = 400;

    /// <summary>The platform's fixture symbol prefix, never a peer and never a valuation subject.</summary>
    public const string FixtureSymbolPrefix = "SMOKE";

    /// <summary>What the coverage read is, stated once so no caller paraphrases it.</summary>
    public const string CoverageNote =
        "This read measures the record, it does not value the company: every figure is a recorded fact or a derivation " +
        "stated as one, no parameter here was chosen by the platform, and a method the record cannot support is named " +
        "with the fact it lacks rather than estimated.";

    /// <summary>What a peer median is, and is not.</summary>
    public const string CohortNote =
        "A peer median is only as good as its cohort: the platform refuses a median below three assessable peers, states " +
        "the dispersion beside it, and labels every multiple trailing-twelve-month — which is backward-looking by " +
        "construction (PIQ 09 §6). The subject is never its own peer.";

    private readonly IOpportunityQueryService _opportunities;
    private readonly IFinancialPerformanceService _financials;
    private readonly IOpportunityBarRepository _bars;
    private readonly IValuationAssumptionService _assumptions;
    private readonly IConfiguration _configuration;

    /// <summary>Creates the service.</summary>
    /// <param name="opportunities">Canonical opportunity reads.</param>
    /// <param name="financials">Recorded statement reads.</param>
    /// <param name="bars">Recorded bar reads.</param>
    /// <param name="assumptions">The analyst's authored parameters, which name the cohort when they name peers (<c>WI-0261</c>).</param>
    /// <param name="configuration">Host configuration, which carries an operator's depositary ratios.</param>
    public ValuationInputService(
        IOpportunityQueryService opportunities,
        IFinancialPerformanceService financials,
        IOpportunityBarRepository bars,
        IValuationAssumptionService assumptions,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(opportunities);
        ArgumentNullException.ThrowIfNull(financials);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(assumptions);

        _opportunities = opportunities;
        _financials = financials;
        _bars = bars;
        _assumptions = assumptions;
        _configuration = configuration;
    }

    /// <inheritdoc />
    public async Task<(ValuationAggregates Aggregates, IReadOnlyList<ValuationMethodCoverage> Coverage)> ReadAggregatesAsync(
        Guid opportunityId,
        string? symbol = null,
        CancellationToken cancellationToken = default)
    {
        var history = await _financials.GetHistoryAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        var periods = history.Periods
            .Select(period => new ValuationStatementPeriod(
                period.PeriodEndDate,
                period.FiscalQuarter,
                period.Revenue,
                period.NetIncome,
                period.EPS,
                period.FreeCashFlow,
                period.OperatingIncome,
                period.DepreciationAndAmortization,
                period.TotalAssets,
                period.TotalLiabilities,
                period.TotalDebt,
                period.CashAndEquivalents,
                period.SharesOutstanding,
                period.DividendsPerShare))
            .ToArray();
        var series = await _bars
            .ReadRecentAsync(opportunityId, BarReadSize, cancellationToken)
            .ConfigureAwait(false);

        var bars = series is null
            ? []
            : series.Bars
                .Select(bar => new ValuationBar(bar.TradingDate, bar.Close, bar.Dividend))
                .ToArray();

        var (ratio, ratioSource) = DepositaryRatio(symbol);
        var aggregates = ValuationAggregateCalculator.Compute(periods, bars, ratio, ratioSource);

        return (aggregates, ValuationCoverageCalculator.Assess(aggregates));
    }

    /// <inheritdoc />
    public async Task<ValuationInputsModel?> GetInputsAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var (aggregates, coverage) = await ReadAggregatesAsync(opportunity.Summary.OpportunityId, opportunity.Summary.Symbol, cancellationToken).ConfigureAwait(false);

        return new ValuationInputsModel(
            opportunity.Summary.OpportunityId,
            opportunity.Summary.Symbol,
            opportunity.Summary.Sector,
            aggregates.Basis,
            aggregates.Absence,
            aggregates.PeriodsRead,
            aggregates.QuarterlyPeriods,
            aggregates.LastPeriodEnd,
            aggregates.LastSession,
            Inputs(aggregates),
            coverage.Select(row => new ValuationMethodModel(row.Method, row.IsAssessable, row.Reason)).ToArray(),
            CoverageNote);
    }

    /// <inheritdoc />
    public async Task<ValuationCohortModel?> GetCohortAsync(
        Guid opportunityId,
        IReadOnlyList<Guid>? peers = null,
        CancellationToken cancellationToken = default)
    {
        var opportunity = await _opportunities.GetAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        var sector = opportunity.Summary.Sector;

        // WI-0261: the analyst's authored peers are the cohort when the current assumption set names them, because the
        // companies a valuation should be compared against are usually not the companies this platform tracks. An explicit
        // ?peers= list still wins: the caller is naming a cohort for this read, and a query value is not an authored record.
        if (peers is not { Count: > 0 })
        {
            var authored = await _assumptions.GetActiveAsync(opportunityId, cancellationToken).ConfigureAwait(false);

            if (authored is { Peers.Count: > 0 })
            {
                return AuthoredCohort(opportunity.Summary, authored);
            }
        }

        var candidates = peers is { Count: > 0 }
            ? await NamedPeersAsync(peers, cancellationToken).ConfigureAwait(false)
            : await SectorPeersAsync(sector, cancellationToken).ConfigureAwait(false);

        var rows = new List<PeerMultipleRow>(candidates.Count);
        var excluded = new List<string>(2);

        foreach (var peer in candidates.OrderBy(item => item.Symbol, StringComparer.Ordinal))
        {
            if (peer.OpportunityId == opportunityId)
            {
                continue;
            }

            if (peer.Symbol.StartsWith(FixtureSymbolPrefix, StringComparison.OrdinalIgnoreCase))
            {
                excluded.Add($"{peer.Symbol} (platform fixture)");
                continue;
            }

            var (aggregates, _) = await ReadAggregatesAsync(peer.OpportunityId, peer.Symbol, cancellationToken).ConfigureAwait(false);

            var pe = Multiple(aggregates.LastClose, aggregates.Eps);
            var ps = Multiple(
                aggregates.LastClose is { } close && aggregates.SharesOutstanding is { } shares
                    ? close * shares
                    : null,
                aggregates.Revenue);

            // WAVE-4.4 (WI-0246, DEC-183): the tracked cohort also carries an EV/EBITDA, derived from the same record — the
            // market value plus net debt over EBITDA — so the enterprise-value measure has a median of its own kind.
            var ebitda = Multiple(
                aggregates.LastClose is { } marketClose && aggregates.SharesOutstanding is { } marketShares &&
                aggregates.Stocks is { TotalDebt: { } debt, CashAndEquivalents: { } cash }
                    ? (marketClose * marketShares) + (debt - cash)
                    : null,
                aggregates.OperatingIncome is { } operating && aggregates.DepreciationAndAmortization is { } depreciation
                    ? operating + depreciation
                    : null);

            rows.Add(new PeerMultipleRow(peer.Symbol, peer.Sector, pe, ps, Note(aggregates, pe, ps, ebitda), ebitda));
        }

        var peMedian = PeerMultipleCalculator.Median(PeerMeasures.PriceToEarnings, rows.Select(row => row.Pe).ToArray());
        var psMedian = PeerMultipleCalculator.Median(PeerMeasures.PriceToSales, rows.Select(row => row.Ps).ToArray());
        var ebitdaMedian = PeerMultipleCalculator.Median(
            PeerMeasures.EnterpriseValueToEbitda,
            rows.Select(row => row.Ebitda).ToArray());

        var basis = peers is { Count: > 0 }
            ? $"Cohort named by the caller: {peers.Count} opportunity identifier(s); the subject is never its own peer" +
              (excluded.Count == 0 ? "." : $", and {string.Join(", ", excluded)} was excluded as not a peer.")
            : $"Tracked opportunities whose recorded sector is '{sector}': the subject is excluded as its own peer" +
              (excluded.Count == 0 ? "." : $", and {string.Join(", ", excluded)} was excluded as not a peer.");

        return new ValuationCohortModel(
            opportunity.Summary.OpportunityId,
            opportunity.Summary.Symbol,
            sector,
            basis,
            rows,
            peMedian,
            psMedian,
            ebitdaMedian,
            [],
            [],
            CohortNote);
    }

    /// <summary>
    /// The cohort the analyst authored (<c>WI-0261</c>): the named peers with their metric, multiple, source, date and caveat,
    /// and one median per metric — never a P/FFO multiple averaged with a P/E one.
    /// </summary>
    private static ValuationCohortModel AuthoredCohort(OpportunitySummaryModel subject, ValuationAssumptionSetModel set)
    {
        var references = set.Peers
            .Where(peer => !string.Equals(peer.Symbol, subject.Symbol, StringComparison.OrdinalIgnoreCase))
            .Select(peer => new ValuationAuthoredPeerModel(
                peer.Symbol,
                peer.Metric,
                peer.Multiple,
                peer.Source,
                peer.AsOf,
                peer.Caveat))
            .ToArray();

        var self = references.Length == set.Peers.Count
            ? string.Empty
            : $" The subject '{subject.Symbol}' is excluded as its own peer.";

        var medians = references
            .GroupBy(peer => peer.Metric, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => PeerMultipleCalculator.Median(
                group.Key,
                group.Select(peer => (decimal?)peer.Multiple).ToArray()))
            .ToArray();

        return new ValuationCohortModel(
            subject.OpportunityId,
            subject.Symbol,
            subject.Sector,
            $"Cohort authored by the analyst in assumption set version {set.Version} ({set.Author}, " +
            $"{set.AuthoredAt:yyyy-MM-dd}): {references.Length} named peer reference(s). The tracked cohort was not used, " +
            $"because the companies a valuation is compared against are usually not the ones this platform tracks." +
            self,
            [],
            NotRead(PeerMeasures.PriceToEarnings),
            NotRead(PeerMeasures.PriceToSales),
            NotRead(PeerMeasures.EnterpriseValueToEbitda),
            references,
            medians,
            CohortNote);
    }

    private static PeerMultipleMedian NotRead(string measure) =>
        new(
            measure,
            false,
            null,
            0,
            0,
            null,
            null,
            "The tracked cohort was not read: the opportunity's current assumption set names its own peers, and those are the cohort (WI-0261).");

    private async Task<List<OpportunitySummaryModel>> SectorPeersAsync(string sector, CancellationToken cancellationToken)
    {
        var page = await _opportunities
            .ListAsync(
                new OpportunityQueryFilter(Sector: sector, Take: OpportunityQueryFilter.MaxTake),
                cancellationToken)
            .ConfigureAwait(false);

        return page.Items.ToList();
    }

    private async Task<List<OpportunitySummaryModel>> NamedPeersAsync(
        IReadOnlyList<Guid> peers,
        CancellationToken cancellationToken)
    {
        var summaries = new List<OpportunitySummaryModel>(peers.Count);

        foreach (var peerId in peers.Distinct())
        {
            var detail = await _opportunities.GetAsync(peerId, cancellationToken).ConfigureAwait(false);

            if (detail is not null)
            {
                summaries.Add(detail.Summary);
            }
        }

        return summaries;
    }

    /// <summary>
    /// The depositary ratio an operator recorded for a symbol, and the source of it (<c>WI-0278</c>).
    /// </summary>
    /// <remarks>
    /// A depositary receipt trades a bundle of the underlying's shares (TSM: one ADS for five common shares), so a count
    /// reported in common shares must be divided before it meets the ADR price. The ratio is an <b>authored fact with a
    /// source</b>, recorded as configuration rather than inferred from a price: a platform that guessed the ratio would
    /// publish a market capitalisation no reader could check, and a wrong one is worse than an absence. The alternative —
    /// a column on the identity with an administrator route — needs a schema change and a write surface of its own, and is
    /// recorded as the follow-up in the item.
    /// </remarks>
    private (decimal? Ratio, string? Source) DepositaryRatio(string? symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            return (null, null);
        }

        var configured = _configuration[$"Valuation:DepositaryRatios:{symbol}"];
        var source = _configuration[$"Valuation:DepositaryRatioSources:{symbol}"];

        return decimal.TryParse(configured, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var ratio) && ratio > 0m
            ? (ratio, string.IsNullOrWhiteSpace(source) ? null : source)
            : (null, null);
    }

    private static decimal? Multiple(decimal? numerator, decimal? denominator) =>
        numerator is > 0m && denominator is > 0m
            ? Math.Round(numerator.Value / denominator.Value, 4, MidpointRounding.AwayFromZero)
            : null;

    private static string? Note(ValuationAggregates aggregates, decimal? pe, decimal? ps, decimal? ebitda = null)
    {
        if (pe is not null && ps is not null && ebitda is not null)
        {
            return null;
        }

        if (aggregates.Absence is not null)
        {
            return aggregates.Absence;
        }

        return aggregates.LastClose is null
            ? "No daily bar is recorded for this peer, so it has no price to measure against."
            : "The trailing-twelve-month EPS or revenue this multiple divides by is not positive, so the multiple is undefined rather than zero.";
    }

    private static IReadOnlyList<ValuationInputModel> Inputs(ValuationAggregates aggregates)
    {
        const string StockAbsence =
            "The latest recorded period does not carry this fact, so it is absent rather than zero — a balance sheet is a position at an instant, and this record's instant does not state it.";

        var stocks = aggregates.Stocks;
        var derivations = ValuationDerivationCalculator.Compute(aggregates);

        return
        [
            Statement("Revenue (trailing twelve months)", aggregates.Revenue, aggregates.LastPeriodEnd, aggregates.Absence),
            Statement("Net income (trailing twelve months)", aggregates.NetIncome, aggregates.LastPeriodEnd, aggregates.Absence),
            Statement("Earnings per share (trailing twelve months)", aggregates.Eps, aggregates.LastPeriodEnd, aggregates.Absence),
            Statement("Free cash flow (trailing twelve months)", aggregates.FreeCashFlow, aggregates.LastPeriodEnd, aggregates.Absence),
            Statement("Operating income (trailing twelve months)", aggregates.OperatingIncome, aggregates.LastPeriodEnd, aggregates.Absence),
            Statement("Depreciation and amortisation (trailing twelve months)", aggregates.DepreciationAndAmortization, aggregates.LastPeriodEnd, aggregates.Absence),
            new ValuationInputModel(
                "Dividends per share (trailing twelve months)",
                "recorded",
                aggregates.DividendsPerShare,
                aggregates.LastSession,
                aggregates.DividendsPerShare is null ? "absent" : "recorded",
                aggregates.DividendsPerShare is null
                    ? "No dividend is recorded for this ticker in the trailing twelve months, by the statement line or by the bar events; a non-payer is not a zero."
                    : null,
                aggregates.DividendsSource),
            new ValuationInputModel(
                "Shares outstanding",
                "recorded",
                aggregates.SharesOutstanding,
                stocks?.AsOf ?? aggregates.LastPeriodEnd,
                aggregates.SharesOutstanding is null
                    ? "absent"
                    : aggregates.SharesSource == ValuationAggregateCalculator.DerivedSharesSource ? "derived" : "recorded",
                aggregates.SharesOutstanding is null
                    ? "No share count is recorded: the statement carries none and net income ÷ EPS is not positive."
                    : null,
                aggregates.SharesSource),
            new ValuationInputModel(
                "Last recorded close",
                "bar",
                aggregates.LastClose,
                aggregates.LastSession,
                aggregates.LastClose is null ? "absent" : "recorded",
                aggregates.LastClose is null ? "No daily bar is recorded for this opportunity." : null),
            Stock("Total assets", stocks?.TotalAssets, stocks?.AsOf, StockAbsence),
            Stock("Total liabilities", stocks?.TotalLiabilities, stocks?.AsOf, StockAbsence),
            Stock("Total debt", stocks?.TotalDebt, stocks?.AsOf, StockAbsence),
            Stock("Cash and equivalents", stocks?.CashAndEquivalents, stocks?.AsOf, StockAbsence),
            Derived(derivations.MarketCapitalization, stocks?.AsOf ?? aggregates.LastSession),
            Derived(derivations.EnterpriseValue, stocks?.AsOf ?? aggregates.LastSession),
            Derived(derivations.Ebitda, aggregates.LastPeriodEnd),
        ];
    }

    private static ValuationInputModel Derived(ValuationDerivedValue value, DateTime? asOf) =>
        new(
            value.Name,
            "derived",
            value.Value,
            asOf,
            value.Value is null ? "absent" : "derived",
            value.Absence,
            value.Basis);

    private static ValuationInputModel Stock(string name, decimal? value, DateTime? asOf, string absence) =>
        new(
            name,
            "statement",
            value,
            asOf,
            value is null ? "absent" : "recorded",
            value is null ? absence : null);

    private static ValuationInputModel Statement(string name, decimal? value, DateTime? asOf, string? absence) =>
        new(
            name,
            "statement",
            value,
            asOf,
            value is null ? "absent" : "recorded",
            value is null
                ? absence ?? "The record does not hold this statement figure."
                : null);
}

