using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PIQ.Domain.Analytics;
using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Domain.Normalization;
using PIQ.Domain.Search;
using PIQ.Domain.Security;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.Infrastructure.Persistence;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// The single write path from a provider payload to the three sinks (PIQ 07 §5): canonical rows in SQL
/// Server, searchable text in PostgreSQL and the raw artifact in the content catalog — each write carrying
/// provenance, each fact fingerprinted so re-delivery is harmless. Connectors and jobs never write
/// directly; they call this.
/// </summary>
public sealed class CanonicalIngestionService : ICanonicalIngestionService
{
    private readonly SqlServerDbContext _db;
    private readonly ICanonicalDataNormalizer _normalizer;
    private readonly IKnowledgeSearchRepository _search;
    private readonly IEventMetadataRepository _eventMetadata;
    private readonly IContentCatalog _catalog;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CanonicalIngestionService> _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="db">Relational system of record.</param>
    /// <param name="normalizer">Vendor-aware payload reader.</param>
    /// <param name="search">PostgreSQL knowledge projection.</param>
    /// <param name="eventMetadata">PostgreSQL <c>jsonb</c> event metadata store.</param>
    /// <param name="catalog">Unstructured content catalog.</param>
    /// <param name="timeProvider">Clock for run timestamps.</param>
    /// <param name="logger">Logger for ingestion diagnostics.</param>
    public CanonicalIngestionService(
        SqlServerDbContext db,
        ICanonicalDataNormalizer normalizer,
        IKnowledgeSearchRepository search,
        IEventMetadataRepository eventMetadata,
        IContentCatalog catalog,
        TimeProvider timeProvider,
        ILogger<CanonicalIngestionService> logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(normalizer);
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(eventMetadata);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _db = db;
        _normalizer = normalizer;
        _search = search;
        _eventMetadata = eventMetadata;
        _catalog = catalog;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IngestionResult> IngestAsync(
        IngestionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var startedAt = _timeProvider.GetUtcNow();
        var response = request.Response;
        var outcome = _normalizer.Normalize(response);
        var provenance = request.JobId is null ? outcome.Provenance : outcome.Provenance with { JobId = request.JobId };
        // WI-0267: a payload that names no security is refused, not admitted under a placeholder. The fallback used to be
        // the literal "unknown", which minted an opportunity no reader could use and every list had to hide.
        var symbol = FirstNonEmpty(outcome.Symbol, response.Symbol);

        if (string.IsNullOrWhiteSpace(symbol))
        {
            throw new ProviderPayloadException(
                $"The {response.ProviderId} payload for '{response.Dataset}' carries no symbol, so it cannot identify a " +
                "security; nothing was written (WI-0267).");
        }
        var opportunity = await ResolveOpportunityAsync(request.OpportunityId, symbol, outcome.Identity, cancellationToken)
            .ConfigureAwait(false);

        var drafts = BuildDrafts(outcome, provenance, opportunity.OpportunityId);
        var eventMetadata = BuildEventMetadata(drafts, opportunity.OpportunityId, provenance, outcome);
        var alreadyRecorded = await LoadRecordedFingerprintsAsync(drafts, cancellationToken).ConfigureAwait(false);

        var inserted = 0;
        var updated = 0;
        var records = new List<ConnectorIngestionRecord>();
        string? catalogPath = null;

        // The run row is created up front so every fact it accounts for can reference it: a record written
        // without its run would violate the provenance foreign key, and a run written without its records
        // would claim work it cannot show. One unit of work, one identity (PIQ 07 §5).
        var run = new ConnectorIngestionRun
        {
            RunId = Guid.NewGuid(),
            ProviderId = provenance.ProviderId,
            Dataset = outcome.Dataset,
            Category = outcome.Category,
            JobId = provenance.JobId,
            OpportunityId = opportunity.OpportunityId,
            StartedAt = startedAt,
            ItemCount = outcome.CanonicalEntityCount,
            Outcome = outcome.Warnings.Count > 0 ? IngestionOutcome.PartiallySucceeded : IngestionOutcome.Succeeded,
        };

        try
        {
            if (outcome.RawPayload is { } raw)
            {
                var stored = await StoreRawPayloadAsync(opportunity.OpportunityId, raw, cancellationToken)
                    .ConfigureAwait(false);
                catalogPath = stored.CatalogPath;
            }

            foreach (var draft in drafts)
            {
                var recorded = alreadyRecorded.Contains(draft.Fingerprint);

                // A redelivery is not a reason to skip the canonical row (WI-0276). The fingerprint hashes the payload,
                // so the facts are identical — but the row may have been written before the model carried some of them,
                // and re-applying is what fills a column the model gained since. The provenance row is still written
                // once: a redelivery does not invent a second fact.
                var modifiedBefore = ModifiedCount();
                var write = await ApplyAsync(opportunity, draft, catalogPath, cancellationToken).ConfigureAwait(false);
                var changed = write == WriteOutcome.Inserted || ModifiedCount() > modifiedBefore;

                if (write == WriteOutcome.Inserted)
                {
                    inserted++;
                }
                else if (changed)
                {
                    updated++;
                }

                if (recorded)
                {
                    continue;
                }

                records.Add(new ConnectorIngestionRecord
                {
                    RecordId = Guid.NewGuid(),
                    RunId = run.RunId,
                    ProviderId = provenance.ProviderId,
                    Feed = provenance.Feed,
                    TermsVersion = provenance.TermsVersion,
                    Category = outcome.Category,
                    EntityType = draft.EntityType,
                    Fingerprint = draft.Fingerprint,
                    NaturalKey = draft.NaturalKey,
                    EffectiveDate = draft.EffectiveDate,
                    RetrievedAt = provenance.RetrievedAt,
                    OpportunityId = opportunity.OpportunityId,
                    CatalogPath = catalogPath,
                });
            }

            var documents = outcome.SearchDocuments
                .Select(document => PrepareDocument(document, opportunity.OpportunityId))
                .ToArray();

            // WAVE-5.2 (WI-0298): a recorded session also carries the snapshot's price, with its session. The quote endpoint is
            // the one the platform cannot reach on this host, so the price a reader sees is the last recorded close beside the
            // date it belongs to — never a fabricated quote.
            await ApplySnapshotAsync(
                    opportunity,
                    drafts.Select(draft => draft.Payload).OfType<TradeBar>().ToArray(),
                    cancellationToken)
                .ConfigureAwait(false);

            run.CompletedAt = _timeProvider.GetUtcNow();
            run.CanonicalRowsWritten = inserted + updated;
            run.SearchDocumentsWritten = documents.Length;
            run.Detail = outcome.Warnings.Count == 0 ? null : string.Join(" | ", outcome.Warnings);

            _db.ConnectorIngestionRecords.AddRange(records);
            _db.ConnectorIngestionRuns.Add(run);
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            var indexed = 0;
            string? projectionFailure = null;

            try
            {
                indexed = await _search.IndexAsync(documents, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                projectionFailure = exception.Message;
            }

            // WAVE-5.2 (WI-0299): the projection is the second store, so its result is recorded on the run rather than left to a
            // caller that only saw the canonical rows. A short write leaves the run PartiallySucceeded with the counts, and the
            // canonical rows stand because the projection is derived and rebuildable.
            var projection = IngestionProjectionRule.Evaluate(documents.Length, indexed, projectionFailure);
            var warnings = outcome.Warnings.ToList();

            if (projection.Detail is { } projectionDetail)
            {
                warnings.Add(projectionDetail);
                run.Outcome = projection.Outcome;
                run.Detail = string.Join(" | ", warnings);
                run.SearchDocumentsWritten = indexed;
                await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }

            // Events are also semi-structured, so the same evidence is projected into PostgreSQL as jsonb (PIQ 02,
            // §4.2). The entry identity is the fact's own fingerprint, which is why this write follows the canonical
            // one and why re-delivering the payload updates a row instead of appending a second (DEC-026, DEC-033).
            if (eventMetadata.Count > 0)
            {
                var metadataWritten = await _eventMetadata
                    .UpsertAsync(eventMetadata, cancellationToken)
                    .ConfigureAwait(false);

                _logger.LogInformation(
                    "Projected {EventMetadataCount} event(s) into the PostgreSQL metadata store for opportunity " +
                    "{OpportunityId} from provider '{ProviderId}'",
                    metadataWritten,
                    opportunity.OpportunityId,
                    provenance.ProviderId);
            }

            return new IngestionResult(
                run.RunId,
                opportunity.OpportunityId,
                inserted,
                updated,
                records.Count,
                indexed,
                catalogPath,
                outcome.Warnings);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await RecordFailureAsync(startedAt, provenance, outcome, opportunity.OpportunityId, exception, cancellationToken)
                .ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Builds the fact drafts a canonical outcome would write, without touching a sink.</summary>
    private static List<FactDraft> BuildDrafts(
        NormalizationOutcome outcome,
        ProviderProvenance provenance,
        Guid opportunityId)
    {
        var drafts = new List<FactDraft>();
        var provider = provenance.ProviderId;
        var symbol = outcome.Symbol ?? "unknown";

        void Add(string entityType, string naturalKey, DateOnly effectiveDate, object payload, string content)
        {
            drafts.Add(new FactDraft(
                entityType,
                naturalKey,
                effectiveDate,
                CanonicalFingerprint.Create(provider, entityType, naturalKey, effectiveDate, Hash(content)),
                payload));
        }

        if (outcome.Identity is { } identity)
        {
            Add(
                nameof(SecurityIdentity),
                symbol.ToUpperInvariant(),
                DateOnly.FromDateTime(provenance.RetrievedAt.UtcDateTime),
                identity,
                string.Join('|', identity.Symbol, identity.CompanyName, identity.Exchange, identity.AssetType,
                    identity.Sector, identity.Industry, identity.Country, identity.Currency, identity.IPODate));
        }

        if (outcome.MarketStatistics is { } statistics)
        {
            Add(
                nameof(MarketStatistics),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{provenance.RetrievedAt.UtcDateTime:yyyy-MM-dd}"),
                DateOnly.FromDateTime(provenance.RetrievedAt.UtcDateTime),
                statistics,
                string.Join('|', statistics.PreviousClose, statistics.Open, statistics.Bid, statistics.Ask,
                    statistics.YearHigh, statistics.YearLow, statistics.MarketCap, statistics.Beta,
                    statistics.PERatio, statistics.EPS, statistics.DividendYield, statistics.TargetPrice,
                    statistics.Price, statistics.QuotedAt));
        }

        foreach (var contract in outcome.OptionContracts)
        {
            // WAVE-5.2 (WI-0302): a listed contract is a canonical fact keyed by the provider's own contract identifier,
            // effective at its expiry — the same contract re-delivered updates its quotes rather than appending a row.
            Add(
                nameof(OptionContract),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{contract.ContractId}"),
                DateOnly.FromDateTime(contract.ExpirationDate),
                contract,
                string.Join('|', contract.ContractId, contract.OptionType, contract.Strike, contract.ExpirationDate,
                    contract.Bid, contract.Ask, contract.LastPrice, contract.Volume, contract.OpenInterest,
                    contract.ImpliedVolatility, contract.Delta, contract.Gamma, contract.Theta, contract.Vega, contract.Rho));
        }

        foreach (var bar in outcome.TradeBars)
        {
            var date = DateOnly.FromDateTime(bar.TradingDate);

            Add(
                nameof(TradeBar),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{date:yyyy-MM-dd}"),
                date,
                bar,
                string.Join('|', bar.Open, bar.High, bar.Low, bar.Close, bar.AdjustedClose, bar.Volume,
                    bar.Dividend, bar.SplitRatio));
        }

        foreach (var period in outcome.FinancialPeriods)
        {
            var date = DateOnly.FromDateTime(period.PeriodEndDate);

            Add(
                nameof(FinancialPeriod),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{date:yyyy-MM-dd}"),
                date,
                period,
                string.Join('|', period.Revenue, period.GrossProfit, period.OperatingIncome, period.NetIncome,
                    period.EPS, period.RDExpense, period.CapEx, period.FreeCashFlow, period.COGS,
                    period.FiscalQuarter, period.FiscalYear));
        }

        foreach (var segment in outcome.SegmentPerformances)
        {
            var date = DateOnly.FromDateTime(provenance.RetrievedAt.UtcDateTime);

            Add(
                nameof(SegmentPerformance),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{segment.SegmentName}"),
                date,
                segment,
                string.Join('|', segment.SegmentName, segment.Revenue, segment.GrowthPercent));
        }

        foreach (var news in outcome.News)
        {
            var date = DateOnly.FromDateTime(news.PublishedDate);

            Add(
                nameof(NewsItem),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{date:yyyy-MM-dd}|{news.Headline}"),
                date,
                news,
                string.Join('|', news.Headline, news.Summary, news.Sentiment, news.Category, news.Source));
        }

        foreach (var corporateEvent in outcome.CorporateEvents)
        {
            var date = DateOnly.FromDateTime(corporateEvent.EventDate);

            Add(
                nameof(CorporateEvent),
                string.Create(CultureInfo.InvariantCulture, $"{symbol}|{date:yyyy-MM-dd}|{corporateEvent.Title}"),
                date,
                corporateEvent,
                string.Join('|', corporateEvent.EventType, corporateEvent.Title, corporateEvent.Summary,
                    corporateEvent.ImpactClassification));
        }

        foreach (var industryEvent in outcome.IndustryEvents)
        {
            var date = DateOnly.FromDateTime(industryEvent.EventDate);

            // A macro observation is the same fact for every company exposed to it, but the canonical record is an
            // owned row of one opportunity and the ingestion record's fingerprint is unique across the whole database.
            // Keying by series and date alone therefore let the first opportunity's row suppress every later
            // opportunity's identical observation, silently and with no warning (WI-0079). The owner belongs in the
            // key because the record, not the observation, is what is being identified. Corporate events do not need
            // this: their symbol is the opportunity's own ticker.
            Add(
                nameof(IndustryEvent),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{opportunityId:N}|{symbol}|{date:yyyy-MM-dd}|{industryEvent.Title}"),
                date,
                industryEvent,
                string.Join('|', industryEvent.EventType, industryEvent.Title, industryEvent.Summary,
                    industryEvent.ImpactClassification));
        }

        return drafts;
    }

    /// <summary>
    /// Projects the event drafts of one ingestion onto the PostgreSQL <c>jsonb</c> metadata store. Only events are
    /// projected: a trade bar or a statement period has a fixed shape that the relational model already carries,
    /// while an event's recorded facts are the semi-structured payload <c>jsonb</c> exists for (PIQ 02).
    /// </summary>
    /// <param name="drafts">Facts this ingestion would write, each already carrying its fingerprint.</param>
    /// <param name="opportunityId">Canonical opportunity the payload was attached to.</param>
    /// <param name="provenance">Provenance carried by every fact of the payload.</param>
    /// <param name="outcome">Normalized outcome, for the dataset and symbol the events were read from.</param>
    /// <returns>One metadata entry per event draft; empty when the payload carried no events.</returns>
    private static List<EventMetadataEntry> BuildEventMetadata(
        List<FactDraft> drafts,
        Guid opportunityId,
        ProviderProvenance provenance,
        NormalizationOutcome outcome)
    {
        var entries = new List<EventMetadataEntry>();

        foreach (var draft in drafts)
        {
            var context = new EventMetadataFactory.EventMetadataContext(
                opportunityId,
                provenance.ProviderId,
                outcome.Dataset,
                outcome.Symbol,
                draft.NaturalKey,
                draft.Fingerprint);

            switch (draft.Payload)
            {
                case CorporateEvent corporateEvent:
                    entries.Add(EventMetadataFactory.FromCorporateEvent(corporateEvent, context));
                    break;

                case IndustryEvent industryEvent:
                    entries.Add(EventMetadataFactory.FromIndustryEvent(industryEvent, context));
                    break;
            }
        }

        return entries;
    }

    private async Task<HashSet<string>> LoadRecordedFingerprintsAsync(
        List<FactDraft> drafts,
        CancellationToken cancellationToken)
    {
        if (drafts.Count == 0)
        {
            return [];
        }

        var fingerprints = drafts.Select(draft => draft.Fingerprint).Distinct(StringComparer.Ordinal).ToArray();

        var recorded = await _db.ConnectorIngestionRecords
            .Where(record => fingerprints.Contains(record.Fingerprint))
            .Select(record => record.Fingerprint)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new HashSet<string>(recorded, StringComparer.Ordinal);
    }

    /// <summary>
    /// How many tracked entities EF has marked modified and not yet saved. Used to tell "the row was re-applied and
    /// changed" from "the row was re-applied and was already identical" (<c>WI-0276</c>): a redelivery of an unchanged
    /// payload writes nothing, while a redelivery after the model gained a column fills it and is counted.
    /// </summary>
    private int ModifiedCount() =>
        _db.ChangeTracker.Entries().Count(entry => entry.State == EntityState.Modified);

    private async Task<WriteOutcome> ApplyAsync(
        OpportunityItem opportunity,
        FactDraft draft,
        string? catalogPath,
        CancellationToken cancellationToken)
    {
        var opportunityId = opportunity.OpportunityId;

        switch (draft.Payload)
        {
            case SecurityIdentity identity:
                MergeIdentity(opportunity, identity);
                return WriteOutcome.Updated;

            case MarketStatistics statistics:
            {
                var existing = await _db.MarketStatistics
                    .FirstOrDefaultAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    _db.MarketStatistics.Add(statistics);
                    _db.Entry(statistics).Property<Guid>("OpportunityId").CurrentValue = opportunityId;
                    return WriteOutcome.Inserted;
                }

                CopyStatistics(statistics, existing);
                return WriteOutcome.Updated;
            }

            case OptionContract contract:
            {
                var existing = await _db.OptionContracts
                    .FirstOrDefaultAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.ContractId == contract.ContractId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    opportunity.OptionContracts.Add(contract);
                    return WriteOutcome.Inserted;
                }

                existing.OptionType = contract.OptionType;
                existing.Strike = contract.Strike;
                existing.ExpirationDate = contract.ExpirationDate;
                existing.Bid = contract.Bid;
                existing.Ask = contract.Ask;
                existing.LastPrice = contract.LastPrice;
                existing.Volume = contract.Volume;
                existing.OpenInterest = contract.OpenInterest;
                existing.ImpliedVolatility = contract.ImpliedVolatility;
                existing.Delta = contract.Delta;
                existing.Gamma = contract.Gamma;
                existing.Theta = contract.Theta;
                existing.Vega = contract.Vega;
                existing.Rho = contract.Rho;
                return WriteOutcome.Updated;
            }

            case TradeBar bar:
            {
                var date = bar.TradingDate;
                var existing = await _db.TradeBars
                    .FirstOrDefaultAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.TradingDate == date,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    opportunity.MarketHistory.Add(bar);
                    return WriteOutcome.Inserted;
                }

                existing.Open = bar.Open;
                existing.High = bar.High;
                existing.Low = bar.Low;
                existing.Close = bar.Close;
                existing.AdjustedClose = bar.AdjustedClose;
                existing.Volume = bar.Volume;
                existing.Dividend = bar.Dividend;
                existing.SplitRatio = bar.SplitRatio;
                return WriteOutcome.Updated;
            }

            case FinancialPeriod period:
            {
                var periodEnd = period.PeriodEndDate;
                var existing = await _db.FinancialPeriods
                    .FirstOrDefaultAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.PeriodEndDate == periodEnd,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    period.FinancialPeriodId = DeterministicGuid.Create(
                        string.Create(CultureInfo.InvariantCulture, $"financial-period|{opportunityId}|{periodEnd:yyyy-MM-dd}"));
                    opportunity.FinancialHistory.Add(period);
                    return WriteOutcome.Inserted;
                }

                existing.PeriodEndDate = period.PeriodEndDate;
                existing.FiscalQuarter = period.FiscalQuarter;
                existing.FiscalYear = period.FiscalYear;
                existing.Revenue = period.Revenue;
                existing.GrossProfit = period.GrossProfit;
                existing.GrossMarginPercent = period.GrossMarginPercent;
                existing.OperatingIncome = period.OperatingIncome;
                existing.NetIncome = period.NetIncome;
                existing.NetIncomeMarginPercent = period.NetIncomeMarginPercent;
                existing.EPS = period.EPS;
                existing.RDExpense = period.RDExpense;
                existing.CapEx = period.CapEx;
                existing.FreeCashFlow = period.FreeCashFlow;
                existing.GuidanceGrowthPercent = period.GuidanceGrowthPercent;
                existing.COGS = period.COGS;
                existing.TotalAssets = period.TotalAssets;
                existing.TotalLiabilities = period.TotalLiabilities;
                existing.TotalDebt = period.TotalDebt;
                existing.CashAndEquivalents = period.CashAndEquivalents;
                existing.DepreciationAndAmortization = period.DepreciationAndAmortization;
                existing.SharesOutstanding = period.SharesOutstanding;
                existing.DividendsPerShare = period.DividendsPerShare;
                return WriteOutcome.Updated;
            }

            case SegmentPerformance segment:
            {
                var name = segment.SegmentName;
                var existing = await _db.SegmentPerformances
                    .FirstOrDefaultAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.SegmentName == name,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing is null)
                {
                    _db.SegmentPerformances.Add(segment);
                    _db.Entry(segment).Property<Guid>("OpportunityId").CurrentValue = opportunityId;
                    return WriteOutcome.Inserted;
                }

                existing.Revenue = segment.Revenue;
                existing.GrowthPercent = segment.GrowthPercent;
                existing.KeyDrivers = segment.KeyDrivers;
                existing.NarrativeSummary = segment.NarrativeSummary;
                return WriteOutcome.Updated;
            }

            case NewsItem news:
            {
                var headline = news.Headline;
                var published = news.PublishedDate;
                var exists = await _db.NewsItems
                    .AnyAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.Headline == headline &&
                                     candidate.PublishedDate == published,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (exists)
                {
                    return WriteOutcome.Skipped;
                }

                opportunity.News.Add(news);
                return WriteOutcome.Inserted;
            }

            case CorporateEvent corporateEvent:
            {
                var title = corporateEvent.Title;
                var occurred = corporateEvent.EventDate;
                var exists = await _db.CorporateEvents
                    .AnyAsync(
                        candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunityId &&
                                     candidate.Title == title &&
                                     candidate.EventDate == occurred,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (exists)
                {
                    return WriteOutcome.Skipped;
                }

                opportunity.Events.Add(corporateEvent);
                return WriteOutcome.Inserted;
            }

            case IndustryEvent industryEvent:
            {
                var loaded = await _db.Opportunities
                    .Include(candidate => candidate.IndustryProfile.IndustryEvents)
                    .FirstAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
                    .ConfigureAwait(false);

                var exists = loaded.IndustryProfile.IndustryEvents.Any(candidate =>
                    candidate.EventDate == industryEvent.EventDate &&
                    string.Equals(candidate.Title, industryEvent.Title, StringComparison.Ordinal));

                if (exists)
                {
                    return WriteOutcome.Skipped;
                }

                loaded.IndustryProfile.IndustryEvents.Add(industryEvent);
                return WriteOutcome.Inserted;
            }

            default:
                throw new NotSupportedException(
                    $"Ingestion has no writer for payload type '{draft.Payload.GetType().Name}' " +
                    $"(entity '{draft.EntityType}').");
        }
    }

    private static void MergeIdentity(OpportunityItem opportunity, SecurityIdentity identity)
    {
        var target = opportunity.Identity;

        target.Symbol = string.IsNullOrWhiteSpace(identity.Symbol) ? target.Symbol : identity.Symbol;
        target.CompanyName = KeepWhenEmpty(target.CompanyName, identity.CompanyName);
        target.Exchange = KeepWhenEmpty(target.Exchange, identity.Exchange);
        target.AssetType = KeepWhenEmpty(target.AssetType, identity.AssetType);
        target.Sector = KeepWhenEmpty(target.Sector, identity.Sector);
        target.Industry = KeepWhenEmpty(target.Industry, identity.Industry);
        target.SubIndustry = KeepWhenEmpty(target.SubIndustry, identity.SubIndustry);
        target.Country = KeepWhenEmpty(target.Country, identity.Country);
        target.Currency = KeepWhenEmpty(target.Currency, identity.Currency);
        target.IPODate = identity.IPODate == default ? target.IPODate : identity.IPODate;
        target.IsActive = identity.IsActive || target.IsActive;
    }

    /// <summary>
    /// Carries the newest recorded close into the snapshot as its price and session (<c>WAVE-5.2</c>, <c>WI-0298</c>): the price
    /// never moves backwards, and a batch with no session leaves the snapshot alone.
    /// </summary>
    private async Task ApplySnapshotAsync(
        OpportunityItem opportunity,
        IReadOnlyList<TradeBar> bars,
        CancellationToken cancellationToken)
    {
        if (bars.Count == 0)
        {
            return;
        }

        var existing = await _db.MarketStatistics
            .FirstOrDefaultAsync(
                candidate => EF.Property<Guid>(candidate, "OpportunityId") == opportunity.OpportunityId,
                cancellationToken)
            .ConfigureAwait(false);

        if (MarketSnapshotRule.FromBars(bars, existing?.QuotedAt) is not { } point)
        {
            return;
        }

        if (existing is null)
        {
            var created = new MarketStatistics { Price = point.Price, QuotedAt = point.QuotedAt };
            _db.MarketStatistics.Add(created);
            _db.Entry(created).Property<Guid>("OpportunityId").CurrentValue = opportunity.OpportunityId;
            return;
        }

        existing.Price = point.Price;
        existing.QuotedAt = point.QuotedAt;
    }

    private static void CopyStatistics(MarketStatistics source, MarketStatistics target)
    {
        target.PreviousClose = source.PreviousClose;
        target.Open = source.Open;
        target.Bid = source.Bid;
        target.Ask = source.Ask;
        target.YearHigh = source.YearHigh;
        target.YearLow = source.YearLow;
        target.MarketCap = source.MarketCap;
        target.Beta = source.Beta;
        target.PERatio = source.PERatio;
        target.EPS = source.EPS;
        target.DividendYield = source.DividendYield;
        target.TargetPrice = source.TargetPrice;

        // WAVE-5.2 (WI-0298): a quote payload that carries a price also carries its instant; a payload without one leaves the
        // recorded session price untouched.
        if (source.Price is { } price)
        {
            target.Price = price;
            target.QuotedAt = source.QuotedAt;
        }
    }

    private static KnowledgeSearchDocument PrepareDocument(KnowledgeSearchDocument document, Guid opportunityId)
    {
        document.OpportunityId = opportunityId;

        if (document.Id == Guid.Empty)
        {
            document.Id = DeterministicGuid.Create(
                $"{document.Provider}|{document.SourceType}|{document.Title}|{document.PublishedAt:O}");
        }

        return document;
    }

    private async Task<ContentArtifactInfo> StoreRawPayloadAsync(
        Guid opportunityId,
        RawPayloadArtifact raw,
        CancellationToken cancellationToken)
    {
        // The catalog reads from the stream's current position and never disposes it; the caller owns the
        // payload, so a fresh memory stream per artifact is correct.
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes(raw.Content), writable: false);

        return await _catalog.StoreAsync(
                new ContentArtifactUpload
                {
                    OpportunityId = opportunityId,
                    Category = raw.Category,
                    FileName = raw.FileName,
                    ContentType = raw.ContentType,
                    Content = content,
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IngestionRollback?> DiscardNewOpportunityAsync(Guid opportunityId, CancellationToken cancellationToken = default)
    {
        if (opportunityId == Guid.Empty)
        {
            return null;
        }

        var opportunity = await _db.Opportunities
            .FirstOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return null;
        }

        // The projection and the raw payload are derived from the canonical rows; both are rolled back with the row.
        var searchRemoved = await _search.DeleteByOpportunityAsync(opportunityId, cancellationToken).ConfigureAwait(false);

        var artifactsRemoved = 0;
        var branchesRetained = 0;
        string? artifactProblem = null;

        try
        {
            var purge = await _catalog.PurgeAsync(opportunityId, cancellationToken).ConfigureAwait(false);
            artifactsRemoved = purge.PayloadsDeleted + purge.MetadataDeleted;
            branchesRetained = purge.BranchesRetained;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The visible record is what matters; an artifact left behind by a failed purge is an internal file, not a ticker.
            artifactProblem = exception.Message;
            _logger.LogError(exception, "Artifacts for the discarded opportunity {OpportunityId} could not be purged", opportunityId);
        }

        _db.Opportunities.Remove(opportunity);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Discarded opportunity {OpportunityId} because onboarding could not complete: {SearchRemoved} search document(s) removed, " +
            "{ArtifactsRemoved} artifact(s) removed, {BranchesRetained} catalog branch(es) retained",
            opportunityId,
            searchRemoved,
            artifactsRemoved,
            branchesRetained);

        return new IngestionRollback(true, searchRemoved, artifactsRemoved, branchesRetained, artifactProblem);
    }

    private async Task<OpportunityItem> ResolveOpportunityAsync(
        Guid requestedOpportunityId,
        string symbol,
        SecurityIdentity? identity,
        CancellationToken cancellationToken)
    {
        var normalizedSymbol = symbol.Trim().ToUpperInvariant();

        OpportunityItem? opportunity = requestedOpportunityId == Guid.Empty
            ? await _db.Opportunities
                .FirstOrDefaultAsync(candidate => candidate.Identity.Symbol == normalizedSymbol, cancellationToken)
                .ConfigureAwait(false)
            : await _db.Opportunities
                .FirstOrDefaultAsync(candidate => candidate.OpportunityId == requestedOpportunityId, cancellationToken)
                .ConfigureAwait(false);

        if (opportunity is not null)
        {
            return opportunity;
        }

        // WAVE-6.19 (WI-0346): a new opportunity is created with the symbol only. The payload's identity is applied by the identity
        // draft that follows, so the write is visible as a canonical change — copying it here made the merge a no-change update and
        // an ingestion that created a ticker count zero rows, which onboarding read as a refusal.
        opportunity = new OpportunityItem
        {
            OpportunityId = requestedOpportunityId == Guid.Empty ? Guid.NewGuid() : requestedOpportunityId,
            Thesis = new InvestmentThesis { ThesisId = Guid.NewGuid() },
            Identity = new SecurityIdentity
            {
                Symbol = normalizedSymbol,
                IsActive = true,
            },
        };

        _db.Opportunities.Add(opportunity);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Created canonical opportunity {OpportunityId} for symbol '{Symbol}' from a connector payload",
            opportunity.OpportunityId,
            normalizedSymbol);

        return opportunity;
    }

    private async Task RecordFailureAsync(
        DateTimeOffset startedAt,
        ProviderProvenance provenance,
        NormalizationOutcome outcome,
        Guid opportunityId,
        Exception exception,
        CancellationToken cancellationToken)
    {
        try
        {
            // The aborted attempt is still in the change tracker; saving it again would re-trigger the very
            // failure being recorded. Drop it, then write the failure row on its own.
            _db.ChangeTracker.Clear();

            _db.ConnectorIngestionRuns.Add(new ConnectorIngestionRun
            {
                RunId = Guid.NewGuid(),
                ProviderId = provenance.ProviderId,
                Dataset = outcome.Dataset,
                Category = outcome.Category,
                JobId = provenance.JobId,
                OpportunityId = opportunityId == Guid.Empty ? null : opportunityId,
                StartedAt = startedAt,
                CompletedAt = _timeProvider.GetUtcNow(),
                ItemCount = 0,
                CanonicalRowsWritten = 0,
                SearchDocumentsWritten = 0,
                Outcome = IngestionOutcome.Failed,
                Detail = exception.Message,
            });

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception failureRecording)
        {
            _logger.LogError(
                failureRecording,
                "Could not record the failed ingestion run for provider '{ProviderId}' dataset '{Dataset}'",
                provenance.ProviderId,
                outcome.Dataset);
        }
    }

    private static string FirstNonEmpty(params string?[] candidates) =>
        candidates.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate)) ?? string.Empty;

    private static string KeepWhenEmpty(string current, string candidate) =>
        string.IsNullOrWhiteSpace(candidate) ? current : candidate;

    private static string Hash(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private enum WriteOutcome
    {
        Skipped = 0,
        Inserted = 1,
        Updated = 2,
    }

    private sealed record FactDraft(
        string EntityType,
        string NaturalKey,
        DateOnly EffectiveDate,
        string Fingerprint,
        object Payload);
    /// <summary>
    /// The symbol an ingestion may write under, or a refusal (<c>WI-0267</c>).
    /// </summary>
    /// <remarks>
    /// A payload that names no security used to be admitted under the literal <c>unknown</c>, which minted an opportunity
    /// no reader could use and every list had to hide. The boundary is where that stops: nothing is written, and the
    /// refusal says which payload carried nothing to identify.
    /// </remarks>
    /// <param name="outcomeSymbol">The symbol the normalizer read, when it read one.</param>
    /// <param name="responseSymbol">The symbol the connector was called with, when it was called with one.</param>
    /// <param name="providerId">Provider, for the refusal.</param>
    /// <param name="dataset">Dataset, for the refusal.</param>
    /// <returns>The symbol to ingest under.</returns>
    /// <exception cref="ProviderPayloadException">When neither source names a security.</exception>
    public static string RequireSymbol(string? outcomeSymbol, string? responseSymbol, string providerId, string dataset)
    {
        var symbol = FirstNonEmpty(outcomeSymbol, responseSymbol)?.Trim();

        return string.IsNullOrWhiteSpace(symbol)
            ? throw new ProviderPayloadException(
                $"The {providerId} payload for '{dataset}' carries no symbol, so it cannot identify a security; " +
                "nothing was written (WI-0267).")
            : symbol;
    }
}