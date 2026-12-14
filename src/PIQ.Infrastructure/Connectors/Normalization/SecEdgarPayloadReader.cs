using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using PIQ.Domain.Connectors;
using PIQ.Domain.Models;
using PIQ.Domain.Normalization;
using PIQ.Domain.Search;
using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Connectors.Normalization;

/// <summary>
/// Reads SEC EDGAR payloads into canonical financial statements, segment rows and filing events:
/// XBRL company facts (<see cref="FinancialPeriod"/>), an XBRL instance document (segment revenue on the
/// business-segment or product/service axis, <see cref="SegmentPerformance"/>) and the submissions index
/// (10-K/10-Q/8-K notices as <see cref="CorporateEvent"/> plus indexed filing text).
/// </summary>
public sealed class SecEdgarPayloadReader : IProviderPayloadReader
{
    /// <summary>Provider identifier this reader serves.</summary>
    public const string ProviderId = "sec-edgar";

    private static readonly Dictionary<string, string> CompanyFactConcepts = new(StringComparer.Ordinal)
    {
        ["Revenues"] = "revenue",
        ["RevenueFromContractWithCustomerExcludingAssessedTax"] = "revenue",
        ["SalesRevenueNet"] = "revenue",
        ["Revenue"] = "revenue",
        ["GrossProfit"] = "grossProfit",
        ["OperatingIncomeLoss"] = "operatingIncome",
        ["NetIncomeLoss"] = "netIncome",
        ["ProfitLoss"] = "netIncome",
        ["EarningsPerShareDiluted"] = "eps",
        ["EarningsPerShare"] = "eps",
        ["ResearchAndDevelopmentExpense"] = "rdExpense",
        ["PaymentsToAcquirePropertyPlantAndEquipment"] = "capex",
        ["NetCashProvidedByUsedInOperatingActivities"] = "operatingCashFlow",

        // The balance-sheet and per-share facts a valuation reads (WAVE-4.2, DEC-174). Names shared by both taxonomies
        // ("Assets", "Liabilities") appear once because one map serves both blocks.
        ["Assets"] = "assets",
        ["Liabilities"] = "liabilities",
        ["LongTermDebtNoncurrent"] = "debtLongTerm",
        ["LongTermDebtCurrent"] = "debtCurrent",
        ["DebtCurrent"] = "debtCurrent",
        ["BorrowingsNoncurrent"] = "debtLongTerm",
        ["BorrowingsCurrent"] = "debtCurrent",
        ["CashAndCashEquivalentsAtCarryingValue"] = "cash",
        ["CashAndCashEquivalents"] = "cash",
        ["DepreciationDepletionAndAmortization"] = "depreciation",
        ["DepreciationAmortizationAndAccretionNet"] = "depreciation",
        ["DepreciationAndAmortisationExpense"] = "depreciation",
        ["CommonStockSharesOutstanding"] = "shares",
        ["NumberOfSharesOutstanding"] = "shares",
        ["CommonStockDividendsPerShareDeclared"] = "dividendsPerShare",
        ["DividendsPaidPerShare"] = "dividendsPerShare",

        // The names a foreign private issuer's payload actually carries, read from the stored TSM company facts rather
        // than guessed (WI-0277): IFRS calls the borrowings "LongtermBorrowings" and splits depreciation from
        // amortisation, and its dividends-per-share concept has a different name again.
        ["LongtermBorrowings"] = "debtLongTerm",
        ["CurrentPortionOfLongtermBorrowings"] = "debtCurrent",
        ["ShorttermBorrowings"] = "debtCurrent",
        ["DepreciationExpense"] = "depreciationPart",
        ["AmortisationExpense"] = "amortisationPart",
        ["DividendsPaidOrdinarySharesPerShare"] = "dividendsPerShare",
        ["ProfitLossFromOperatingActivities"] = "operatingIncome",
    };

    /// <summary>
    /// Concept blocks a statement may be read from, in order. A domestic filer tags its facts in <c>us-gaap</c>; a foreign
    /// private issuer files a <c>20-F</c> and tags them in <c>ifrs-full</c> (<c>WAVE-4.2</c>, <c>DEC-174</c>), which is why
    /// <c>TSM</c> held 1 241 bars and no statements.
    /// </summary>
    private static readonly string[] ConceptTaxonomies = ["us-gaap", "ifrs-full"];

    /// <summary>
    /// The currency the platform's prices and valuation arithmetic are in. A payload that carries several units is read so
    /// that this one wins, because a statement in one currency beside a price in another is a record no later step can
    /// check (<c>WI-0277</c>).
    /// </summary>
    private const string TradedCurrency = "USD";

    private static readonly HashSet<string> RevenueConceptNames = new(StringComparer.Ordinal)
    {
        "Revenues",
        "RevenueFromContractWithCustomerExcludingAssessedTax",
        "SalesRevenueNet",
    };

    private static readonly HashSet<string> FiledForms = new(StringComparer.Ordinal)
    {
        "10-K",
        "10-Q",
        "8-K",
        // A foreign private issuer's annual and interim reports (WAVE-4.2, DEC-174). Without them a tracked ticker with a
        // full price history and a filed statement gets no statement at all.
        "20-F",
        "40-F",
        "6-K",
    };

    /// <inheritdoc />
    public bool CanRead(string providerId, DataCategory category) =>
        string.Equals(providerId, ProviderId, StringComparison.OrdinalIgnoreCase) &&
        category is DataCategory.FinancialStatements or DataCategory.Filings;

    /// <inheritdoc />
    public NormalizationOutcome Read(ProviderResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return response.Dataset switch
        {
            ProviderDatasets.SecCompanyFacts => ReadCompanyFacts(response),
            ProviderDatasets.SecSegmentInstance => ReadSegmentInstance(response),
            ProviderDatasets.SecFilingsIndex => ReadFilingsIndex(response),
            _ => throw new ProviderPayloadException(
                $"SEC EDGAR dataset '{response.Dataset}' has no reader. Known datasets: " +
                $"'{ProviderDatasets.SecCompanyFacts}', '{ProviderDatasets.SecSegmentInstance}', '{ProviderDatasets.SecFilingsIndex}'."),
        };
    }

    private static NormalizationOutcome ReadCompanyFacts(ProviderResponse response)
    {
        using var document = ParseJson(response);
        var root = document.RootElement;
        var symbol = response.Symbol ?? root.GetStringOrNull("entityName") ?? "unknown";

        var facts = ProviderPayload.PropertyOrNull(root, "facts")
            ?? throw new ProviderPayloadException(
                $"SEC company facts payload for '{symbol}' carries no facts element.");

        var concepts = ConceptBlock(facts);

        if (concepts is null)
        {
            return Empty(response, symbol, "The payload carries no us-gaap or ifrs-full concept block.");
        }

        // One row per period END DATE, because that is what the row's deterministic identity is built from: a payload that
        // repeats an end date under different fiscal labels (the SEC does) would otherwise produce two periods with one key,
        // which EF refuses to attach (WI-0210).
        var byPeriod = new Dictionary<DateOnly, Dictionary<string, decimal>>();
        var fiscalByPeriod = new Dictionary<DateOnly, (int? Year, string? Quarter)>();

        foreach (var concept in concepts.Value.EnumerateObject())
        {
            if (!CompanyFactConcepts.TryGetValue(concept.Name, out var slug))
            {
                continue;
            }

            var units = ProviderPayload.PropertyOrNull(concept.Value, "units");
            if (units is not { ValueKind: JsonValueKind.Object } unitMap)
            {
                continue;
            }

            // A foreign private issuer reports in its own functional currency and adds a convenience translation, so one
            // fact can carry TWD and USD. The platform's prices and its valuation arithmetic are in the security's traded
            // currency, so USD is applied LAST and wins (WI-0277): the alternative is a record whose revenue is in one
            // currency and whose price is in another, which no later step could detect.
            foreach (var unit in unitMap.EnumerateObject()
                         .OrderBy(candidate => string.Equals(candidate.Name, TradedCurrency, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                         .ThenBy(candidate => candidate.Name, StringComparer.Ordinal))
            {
                if (unit.Value.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var fact in unit.Value.EnumerateArray())
                {
                    var form = fact.GetStringOrNull("form");
                    if (form is null || !FiledForms.Contains(form))
                    {
                        continue;
                    }

                    var end = ProviderValues.ParseDate(fact.GetStringOrNull("end"));
                    var value = fact.GetDecimalOrNull("val");

                    if (end is null || value is null)
                    {
                        continue;
                    }

                    var fiscalYear = fact.GetDecimalOrNull("fy") is { } year ? (int)year : (int?)null;

                    if (!byPeriod.TryGetValue(end.Value, out var values))
                    {
                        values = new Dictionary<string, decimal>(StringComparer.Ordinal);
                        byPeriod[end.Value] = values;
                    }

                    // The filing that carries the fiscal label supplies it; a concept without one (gross profit often is)
                    // must not erase a label another concept already gave this period.
                    var fiscalQuarter = fact.GetStringOrNull("fp");
                    if (fiscalByPeriod.TryGetValue(end.Value, out var known))
                    {
                        fiscalByPeriod[end.Value] = (
                            fiscalYear ?? known.Year,
                            string.IsNullOrWhiteSpace(fiscalQuarter) ? known.Quarter : fiscalQuarter);
                    }
                    else
                    {
                        fiscalByPeriod[end.Value] = (fiscalYear, fiscalQuarter);
                    }

                    // EDGAR lists a concept's facts oldest filing first, so later facts overwrite earlier
                    // restatements: the statement reflects the most recently filed value.
                    values[slug] = value.Value;
                }
            }
        }

        var periods = new List<FinancialPeriod>();
        var warnings = new List<string>();

        foreach (var (periodEnd, values) in byPeriod.OrderBy(entry => entry.Key))
        {
            if (!values.TryGetValue("revenue", out var revenue))
            {
                warnings.Add($"Period ending {periodEnd:yyyy-MM-dd}: no revenue concept; statement skipped.");
                continue;
            }

            values.TryGetValue("grossProfit", out var grossProfit);
            values.TryGetValue("operatingIncome", out var operatingIncome);
            values.TryGetValue("netIncome", out var netIncome);
            values.TryGetValue("eps", out var eps);
            values.TryGetValue("rdExpense", out var rdExpense);
            values.TryGetValue("capex", out var capex);
            values.TryGetValue("operatingCashFlow", out var operatingCashFlow);

            // The balance-sheet facts are optional by nature: a filer may tag none, some or all of them (WAVE-4.2).
            values.TryGetValue("assets", out var assets);
            values.TryGetValue("liabilities", out var liabilities);
            values.TryGetValue("cash", out var cash);
            // us-gaap tags one depreciation-and-amortisation concept; IFRS splits it in two, so either part is summed with
            // the other before the single concept is consulted (WI-0277).
            values.TryGetValue("depreciation", out var depreciation);
            values.TryGetValue("depreciationPart", out var depreciationPart);
            values.TryGetValue("amortisationPart", out var amortisationPart);

            var depreciationAndAmortisation = values.ContainsKey("depreciation")
                ? depreciation
                : values.ContainsKey("depreciationPart") || values.ContainsKey("amortisationPart")
                    ? depreciationPart + amortisationPart
                    : (decimal?)null;
            values.TryGetValue("shares", out var shares);
            values.TryGetValue("dividendsPerShare", out var dividendsPerShare);

            var debtLongTerm = values.TryGetValue("debtLongTerm", out var longTerm) ? longTerm : (decimal?)null;
            var debtCurrent = values.TryGetValue("debtCurrent", out var current) ? current : (decimal?)null;

            periods.Add(new FinancialPeriod
            {
                FinancialPeriodId = DeterministicGuid.Create(
                    $"{ProviderId}|statement|{symbol}|{periodEnd:yyyy-MM-dd}"),
                PeriodEndDate = periodEnd.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                FiscalQuarter = ProviderValues.Truncate(fiscalByPeriod[periodEnd].Quarter, 32),
                FiscalYear = fiscalByPeriod[periodEnd].Year?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                Revenue = revenue,
                GrossProfit = grossProfit,
                GrossMarginPercent = revenue == 0m ? 0m : grossProfit / revenue * 100m,
                OperatingIncome = operatingIncome,
                NetIncome = netIncome,
                NetIncomeMarginPercent = revenue == 0m ? 0m : netIncome / revenue * 100m,
                EPS = eps,
                RDExpense = rdExpense,
                CapEx = capex,
                FreeCashFlow = operatingCashFlow == 0m ? 0m : operatingCashFlow - capex,
                COGS = revenue - grossProfit,
                TotalAssets = values.ContainsKey("assets") ? assets : null,
                TotalLiabilities = values.ContainsKey("liabilities") ? liabilities : null,
                TotalDebt = debtLongTerm is null && debtCurrent is null ? null : debtLongTerm.GetValueOrDefault() + debtCurrent.GetValueOrDefault(),
                CashAndEquivalents = values.ContainsKey("cash") ? cash : null,
                DepreciationAndAmortization = depreciationAndAmortisation,
                SharesOutstanding = values.ContainsKey("shares") ? shares : null,
                DividendsPerShare = values.ContainsKey("dividendsPerShare") ? dividendsPerShare : null,
            });
        }

        // A foreign private issuer reports its outstanding shares in the cover-page (dei) block rather than under a
        // statement concept, and the value is "as of" the filing's cover date. It is attached to the latest period only,
        // which is the one the aggregates read as the current position (WI-0278).
        if (CoverShares(facts) is > 0m and var coverShares && periods.Count > 0 && periods[^1].SharesOutstanding is null)
        {
            periods[^1].SharesOutstanding = coverShares;
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            FinancialPeriods = periods,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"sec-companyfacts-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    /// <summary>
    /// Finds the concept block a statement can be read from: <c>us-gaap</c> first, then <c>ifrs-full</c>
    /// (<c>WAVE-4.2</c>, <c>DEC-174</c>).
    /// </summary>
    /// <param name="facts">The payload's <c>facts</c> element.</param>
    /// <returns>The block, or <c>null</c> when the payload carries neither.</returns>
    /// <summary>
    /// The share count a filing states on its cover, read from the <c>dei</c> block, where a foreign private issuer reports
    /// it (TSM has no statement-level share concept at all — <c>WI-0278</c>).
    /// </summary>
    /// <param name="facts">The payload's <c>facts</c> element.</param>
    /// <returns>The most recently dated cover count, or <c>null</c> when the payload carries none.</returns>
    private static decimal? CoverShares(JsonElement facts)
    {
        if (ProviderPayload.PropertyOrNull(facts, "dei") is not { ValueKind: JsonValueKind.Object } dei ||
            ProviderPayload.PropertyOrNull(dei, "EntityCommonStockSharesOutstanding") is not { } concept ||
            ProviderPayload.PropertyOrNull(concept, "units") is not { ValueKind: JsonValueKind.Object } units)
        {
            return null;
        }

        decimal? latest = null;
        DateOnly? latestEnd = null;

        foreach (var unit in units.EnumerateObject())
        {
            if (unit.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var fact in unit.Value.EnumerateArray())
            {
                var end = ProviderValues.ParseDate(fact.GetStringOrNull("end"));
                var value = fact.GetDecimalOrNull("val");

                if (end is null || value is null || (latestEnd is not null && end <= latestEnd))
                {
                    continue;
                }

                latest = value;
                latestEnd = end;
            }
        }

        return latest;
    }

    private static JsonElement? ConceptBlock(JsonElement facts)
    {
        foreach (var taxonomy in ConceptTaxonomies)
        {
            if (ProviderPayload.PropertyOrNull(facts, taxonomy) is { ValueKind: JsonValueKind.Object } block)
            {
                return block;
            }
        }

        return null;
    }

    private static NormalizationOutcome ReadSegmentInstance(ProviderResponse response)
    {
        var document = ParseXml(response);
        var symbol = response.Symbol ?? "unknown";

        // Two axes name revenue by segment, and they are different levels of the same hierarchy. Mixing them in one breakdown
        // would double-count (a product member and the segment that contains it); the business-segment axis wins, and the
        // product/service axis is the fallback for a filer that reports only that (WI-0211).
        var businessContexts = new Dictionary<string, (string Segment, DateOnly PeriodEnd)>(StringComparer.Ordinal);
        var productContexts = new Dictionary<string, (string Segment, DateOnly PeriodEnd)>(StringComparer.Ordinal);

        foreach (var context in document.Descendants().Where(element => element.Name.LocalName == "context"))
        {
            var identifier = context.Attribute("id")?.Value;
            if (string.IsNullOrWhiteSpace(identifier))
            {
                continue;
            }

            var member = context.Descendants()
                .Where(element => element.Name.LocalName == "explicitMember")
                .FirstOrDefault(element =>
                    element.Attribute("dimension")?.Value is { } dimension &&
                    (dimension.EndsWith("StatementBusinessSegmentsAxis", StringComparison.Ordinal) ||
                     dimension.EndsWith("ProductOrServiceAxis", StringComparison.Ordinal)));

            if (member is null)
            {
                continue;
            }

            var dimensionValue = member.Attribute("dimension")?.Value ?? string.Empty;
            var isBusinessSegment = dimensionValue.EndsWith("StatementBusinessSegmentsAxis", StringComparison.Ordinal);

            var periodEnd = context.Descendants()
                .Where(element => element.Name.LocalName is "endDate" or "instant")
                .Select(element => ProviderValues.ParseDate(element.Value))
                .FirstOrDefault(date => date is not null);

            if (periodEnd is null)
            {
                continue;
            }

            var label = (FriendlySegmentName(member.Value), periodEnd.Value);

            if (isBusinessSegment)
            {
                businessContexts[identifier] = label;
            }
            else
            {
                productContexts[identifier] = label;
            }
        }

        var revenueByBusiness = new Dictionary<(DateOnly PeriodEnd, string Segment), decimal>();
        var revenueByProduct = new Dictionary<(DateOnly PeriodEnd, string Segment), decimal>();

        foreach (var fact in document.Root!.Elements())
        {
            if (!RevenueConceptNames.Contains(fact.Name.LocalName))
            {
                continue;
            }

            var contextReference = fact.Attribute("contextRef")?.Value;

            if (contextReference is null)
            {
                continue;
            }

            // The axis is chosen by the facts that exist, not by the contexts that are declared: a filer may declare the
            // business-segment axis and still report its revenue only by product/service (WI-0211).
            var fromBusiness = businessContexts.TryGetValue(contextReference, out var business);
            (string Segment, DateOnly PeriodEnd) context;

            if (fromBusiness)
            {
                context = business;
            }
            else if (productContexts.TryGetValue(contextReference, out var product))
            {
                context = product;
            }
            else
            {
                continue;
            }

            if (!decimal.TryParse(fact.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var revenue))
            {
                continue;
            }

            var key = (context.PeriodEnd, context.Segment);

            if (fromBusiness)
            {
                revenueByBusiness[key] = revenue;
            }
            else
            {
                revenueByProduct[key] = revenue;
            }
        }

        // The higher level wins when it has facts; the product/service axis is the fallback.
        var revenueBySegment = revenueByBusiness.Count > 0 ? revenueByBusiness : revenueByProduct;

        var latestPeriod = revenueBySegment.Count == 0
            ? (DateOnly?)null
            : revenueBySegment.Keys.Max(key => key.PeriodEnd);

        var segments = latestPeriod is null
            ? []
            : revenueBySegment
                .Where(pair => pair.Key.PeriodEnd == latestPeriod)
                .OrderByDescending(pair => pair.Value)
                .Select(pair => new SegmentPerformance
                {
                    SegmentName = ProviderValues.Truncate(pair.Key.Segment, 256),
                    Revenue = pair.Value,
                    GrowthPercent = 0m,
                    KeyDrivers = string.Empty,
                    NarrativeSummary = string.Empty,
                })
                .ToArray();

        var warnings = new List<string>();
        if (segments.Length == 0)
        {
            warnings.Add("The XBRL instance carried no business-segment or product/services revenue facts.");
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            SegmentPerformances = segments,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"sec-segments-{ProviderValues.Truncate(symbol, 32)}.xml",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static NormalizationOutcome ReadFilingsIndex(ProviderResponse response)
    {
        using var document = ParseJson(response);
        var root = document.RootElement;
        var symbol = response.Symbol ?? root.GetStringOrNull("name") ?? "unknown";

        var recent = ProviderPayload.PropertyOrNull(ProviderPayload.PropertyOrNull(root, "filings") ?? root, "recent");
        if (recent is not { ValueKind: JsonValueKind.Object } filings)
        {
            return Empty(response, symbol, "The submissions payload carries no recent filings block.");
        }

        var events = new List<CorporateEvent>();
        var documents = new List<KnowledgeSearchDocument>();
        var warnings = new List<string>();

        foreach (var field in new[] { "accessionNumber", "filingDate", "form", "primaryDocument", "primaryDocDescription" })
        {
            if (ProviderPayload.PropertyOrNull(filings, field) is not { ValueKind: JsonValueKind.Array })
            {
                warnings.Add($"Submissions payload lacks the '{field}' array; the filing index was skipped.");
                return new NormalizationOutcome
                {
                    Provenance = response.Provenance,
                    Category = response.Category,
                    Dataset = response.Dataset,
                    Symbol = symbol,
                    Warnings = warnings,
                };
            }
        }

        var itemsArray = ProviderPayload.PropertyOrNull(filings, "items") is { ValueKind: JsonValueKind.Array } declaredItems
            ? declaredItems
            : default;

        var forms = filings.GetProperty("form");
        var filingDates = filings.GetProperty("filingDate");
        var descriptions = filings.GetProperty("primaryDocDescription");
        var accessions = filings.GetProperty("accessionNumber");
        var primaryDocuments = filings.GetProperty("primaryDocument");
        var count = Math.Min(
            Math.Min(forms.GetArrayLength(), filingDates.GetArrayLength()),
            Math.Min(accessions.GetArrayLength(), descriptions.GetArrayLength()));

        for (var index = 0; index < count; index++)
        {
            var form = forms[index].GetString();
            var filed = ProviderValues.ParseDate(filingDates[index].GetString());

            if (form is null || !FiledForms.Contains(form) || filed is null)
            {
                continue;
            }

            var description = descriptions[index].GetString() ?? form;
            var accession = accessions[index].GetString() ?? string.Empty;
            var primaryDocument = index < primaryDocuments.GetArrayLength()
                ? primaryDocuments[index].GetString() ?? string.Empty
                : string.Empty;

            // WAVE-3.49 (WI-0230): a filing event says what the form means and, for a current report, which items it covers. The
            // identifiers stay in the document metadata and the details line, not in the sentence a reader has to decode.
            var items = itemsArray.ValueKind == JsonValueKind.Array && index < itemsArray.GetArrayLength()
                ? itemsArray[index].GetString() ?? string.Empty
                : string.Empty;
            var formLabel = SecFilingVocabulary.FormLabel(form) ?? description;
            var itemLabels = SecFilingVocabulary.SplitItems(items)
                .Select(item => SecFilingVocabulary.ItemLabel(item) is { } label ? $"{item} {label}" : item)
                .ToArray();

            var title = ProviderValues.Truncate($"{form} — {formLabel}", 256);

            var filedOn = filed.Value.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
            var filer = root.GetStringOrNull("name");
            var filingUrl = string.IsNullOrWhiteSpace(accession) || string.IsNullOrWhiteSpace(root.GetStringOrNull("cik"))
                ? string.Empty
                : $"https://www.sec.gov/Archives/edgar/data/{root.GetStringOrNull("cik")}/" +
                  $"{accession.Replace("-", string.Empty, StringComparison.Ordinal)}/{primaryDocument}";

            var summary = ProviderValues.Truncate(
                (string.IsNullOrWhiteSpace(filer) ? $"A {formLabel.ToLowerInvariant()} was filed" : $"{filer} filed a {formLabel.ToLowerInvariant()}")
                + $" ({form}) on {filedOn}."
                + (itemLabels.Length == 0
                    ? string.Empty
                    : " It covers " + string.Join("; ", itemLabels) + ".")
                + (string.IsNullOrWhiteSpace(description) || string.Equals(description, form, StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : $" The filing describes itself as '{description}'.")
                // The address belongs in the payload as well as the search document: the timeline reads the payload, and a reader
                // should be able to open the filing from the entry (WAVE-3.50, WI-0231).
                + (filingUrl.Length == 0 ? string.Empty : $" Filing: {filingUrl}"),
                2048);

            events.Add(new CorporateEvent
            {
                EventDate = filed.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                EventType = "Filing",
                Title = title,
                Summary = summary,
                ImpactClassification = "Unclassified",
            });

            documents.Add(new KnowledgeSearchDocument
            {
                Id = DeterministicGuid.Create($"{ProviderId}|filing|{accession}"),
                SourceType = SearchSourceType.Filing,
                Symbol = ProviderValues.Truncate(symbol, 32),
                Title = title,
                Body = summary,
                Provider = ProviderId,
                SourceUri = string.IsNullOrWhiteSpace(accession)
                    ? null
                    : $"https://www.sec.gov/Archives/edgar/data/{root.GetStringOrNull("cik")}/" +
                      $"{accession.Replace("-", string.Empty, StringComparison.Ordinal)}/{primaryDocument}",
                PublishedAt = filed.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                MetadataJson = JsonSerializer.Serialize(new Dictionary<string, string>
                {
                    ["form"] = form,
                    ["formLabel"] = formLabel,
                    ["items"] = items,
                    ["accession"] = accession,
                    ["primaryDocument"] = primaryDocument,
                    ["company"] = filer ?? string.Empty,
                    ["filingUrl"] = filingUrl,
                }),
            });
        }

        return new NormalizationOutcome
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            CorporateEvents = events,
            SearchDocuments = documents,
            RawPayload = new RawPayloadArtifact(
                Domain.Content.ContentArtifactCategory.ProviderPayload,
                $"sec-filings-{ProviderValues.Truncate(symbol, 32)}.json",
                response.ContentType,
                response.Payload),
            Warnings = warnings,
        };
    }

    private static string FriendlySegmentName(string member) =>
        ProviderValues.StripMarkup(
            member.Replace("Member", string.Empty, StringComparison.Ordinal)
                .Split(':', StringSplitOptions.RemoveEmptyEntries)
                .LastOrDefault() ?? member);

    private static JsonDocument ParseJson(ProviderResponse response)
    {
        if (response.Format != ProviderPayloadFormat.Json)
        {
            throw new ProviderPayloadException(
                $"SEC EDGAR payload for dataset '{response.Dataset}' is '{response.Format}', not JSON.");
        }

        try
        {
            return JsonDocument.Parse(response.Payload);
        }
        catch (JsonException exception)
        {
            throw new ProviderPayloadException(
                $"SEC EDGAR payload for dataset '{response.Dataset}' is not valid JSON: {exception.Message}",
                exception);
        }
    }

    private static XDocument ParseXml(ProviderResponse response)
    {
        if (response.Format is not (ProviderPayloadFormat.Xbrl or ProviderPayloadFormat.Xml))
        {
            throw new ProviderPayloadException(
                $"SEC EDGAR payload for dataset '{response.Dataset}' is '{response.Format}', not XBRL/XML.");
        }

        var settings = new System.Xml.XmlReaderSettings
        {
            DtdProcessing = System.Xml.DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreWhitespace = true,
        };

        try
        {
            using var reader = System.Xml.XmlReader.Create(new StringReader(response.Payload), settings);
            return XDocument.Load(reader);
        }
        catch (System.Xml.XmlException exception)
        {
            throw new ProviderPayloadException(
                $"SEC EDGAR payload for dataset '{response.Dataset}' is not valid XML: {exception.Message}",
                exception);
        }
    }

    private static NormalizationOutcome Empty(ProviderResponse response, string symbol, string warning) =>
        new()
        {
            Provenance = response.Provenance,
            Category = response.Category,
            Dataset = response.Dataset,
            Symbol = symbol,
            Warnings = [warning],
        };

    /// <summary>Statement period identity: period end, fiscal year and fiscal period label.</summary>
}
