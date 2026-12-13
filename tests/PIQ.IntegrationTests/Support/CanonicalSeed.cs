using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;
using PIQ.Infrastructure.Connectors.Normalization;
using PIQ.Infrastructure.Persistence;
using PIQ.IntegrationTests.Security;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Support;

/// <summary>
/// Seeds and removes canonical opportunities for the WAVE-1.3 suites. Opportunities are created through the
/// ingestion service — never by inserting rows — so the fixtures exercise the same aggregate ingestion produces
/// (AGENTS.md §2.3: ingestion is the single write path). Reported financial rows are appended directly because
/// the SEC payload reader that would produce them is a WAVE-1.2 surface these work items only read; that gap is
/// recorded as a <c>PROPOSED</c> backlog item rather than papered over here.
/// </summary>
internal static class CanonicalSeed
{
    /// <summary>Creates a unique ticker so parallel suites never collide on the symbol index.</summary>
    /// <returns>A ticker unique to this run.</returns>
    public static string NewSymbol() => "P13" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

    /// <summary>Ingests a two-bar daily chart for a new symbol, which materialises the canonical aggregate.</summary>
    /// <param name="factory">Host owning the persistence and ingestion services.</param>
    /// <param name="symbol">Ticker to create.</param>
    /// <param name="close">Latest close price.</param>
    /// <returns>The canonical opportunity identifier and the symbol.</returns>
    public static async Task<Guid> CreateOpportunityAsync(
        PiqWebApplicationFactory factory,
        string symbol,
        decimal close = 190.0m)
    {
        ArgumentNullException.ThrowIfNull(factory);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        var result = await ingestion
            .IngestAsync(new IngestionRequest(ChartPayload(symbol, close)), CancellationToken.None);

        // A real security carries an exchange, and the visibility rule reads it (WI-0265): a harness row without one would
        // be a row no reader could see, which is right for the fixture and wrong for every suite that asserts a read.
        await SetExchangeAsync(factory, result.OpportunityId, "NASDAQ");

        return result.OpportunityId;
    }

    /// <summary>
    /// Ingests an SEC EDGAR company-facts payload against an existing opportunity, so reported statements arrive
    /// through the platform's single write path rather than being appended to the tables (WI-0077).
    /// </summary>
    /// <param name="factory">Host owning the ingestion service.</param>
    /// <param name="opportunityId">Opportunity the statements belong to.</param>
    /// <param name="symbol">Ticker the payload is filed under.</param>
    /// <param name="currentRevenue">Revenue of the latest fiscal year.</param>
    /// <param name="priorRevenue">Revenue of the year before, which is what growth compares against.</param>
    /// <returns>What the ingestion wrote.</returns>
    public static async Task<IngestionResult> IngestCompanyFactsAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string symbol,
        decimal currentRevenue,
        decimal priorRevenue)
    {
        ArgumentNullException.ThrowIfNull(factory);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion
            .IngestAsync(
                new IngestionRequest(
                    CompanyFactsPayload(symbol, currentRevenue, priorRevenue),
                    opportunityId),
                CancellationToken.None);
    }

    /// <summary>
    /// Ingests a daily chart of <paramref name="closes"/> sessions against an existing opportunity, so the technical
    /// and historical dimensions read a series that arrived through the single write path (WI-0024, WI-0025).
    /// </summary>
    /// <param name="factory">Host owning the ingestion service.</param>
    /// <param name="opportunityId">Opportunity the series belongs to.</param>
    /// <param name="symbol">Ticker the payload is filed under.</param>
    /// <param name="closes">Closing prices, oldest first; one bar is written per entry.</param>
    /// <param name="firstSession">
    /// First session the closes are stamped with, midnight UTC. Defaults to 2025-11-01; a suite that needs its sessions
    /// to sit around a recorded event date passes its own.
    /// </param>
    /// <returns>What the ingestion wrote.</returns>
    public static async Task<IngestionResult> IngestBarsAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string symbol,
        IReadOnlyList<decimal> closes,
        DateTimeOffset? firstSession = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(closes);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion
            .IngestAsync(
                new IngestionRequest(ChartSeriesPayload(symbol, closes, firstSession), opportunityId),
                CancellationToken.None);
    }

    /// <summary>
    /// Ingests a Yahoo ticker-profile payload against an existing opportunity, so the recorded <c>Sector</c> and
    /// <c>Industry</c> arrive through the single write path (the profile reader writes a <see cref="SecurityIdentity"/>
    /// which ingestion merges). The sector concentration read (<c>WI-0133</c>) groups by exactly this field.
    /// </summary>
    /// <param name="factory">Host owning the ingestion service.</param>
    /// <param name="opportunityId">Opportunity the profile belongs to.</param>
    /// <param name="symbol">Ticker the payload is filed under.</param>
    /// <param name="sector">Recorded top-level sector.</param>
    /// <param name="industry">Recorded industry.</param>
    /// <returns>What the ingestion wrote.</returns>
    public static async Task<IngestionResult> IngestTickerProfileAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string symbol,
        string sector,
        string industry = "Software",
        string? companyName = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrWhiteSpace(sector);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        var payload = new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooTickerProfile,
            Symbol = symbol,
            Payload = $$"""
                {
                  "quotes": [
                    {
                      "symbol": "{{symbol}}",
                      "longname": "{{(companyName ?? symbol + " Holdings")}}",
                      "shortname": "{{symbol}}",
                      "exchDisp": "NASDAQ",
                      "quoteType": "EQUITY",
                      "sector": "{{sector}}",
                      "industry": "{{industry}}"
                    }
                  ]
                }
                """,
            Provenance = new ProviderProvenance(
                "yahoo",
                "ticker-profile-v1",
                "yahoo-public-terms-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };

        return await ingestion
            .IngestAsync(new IngestionRequest(payload, opportunityId), CancellationToken.None);
    }

    /// <summary>
    /// Appends recorded option contracts to an opportunity. <c>OptionContracts</c> has <b>no ingestion path</b> yet — no
    /// connector payload reader produces a contract — so the risk suites append the rows directly, exactly as the
    /// financial suites append reported periods for the same reason. The gap is logged as a <c>PROPOSED</c> backlog item
    /// (<c>WI-0138</c>) rather than papered over here.
    /// </summary>
    /// <param name="factory">Host owning the persistence services.</param>
    /// <param name="opportunityId">Opportunity the contracts belong to.</param>
    /// <param name="contracts">Contracts to append; the recorded option type decides their exposure bucket.</param>
    public static async Task AddOptionContractsAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        params OptionContract[] contracts)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(contracts);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        foreach (var contract in contracts)
        {
            db.OptionContracts.Add(contract);

            // The options table carries a shadow foreign key and no navigation on the aggregate, as the financial tables
            // do; the link is set on the entry rather than through a property.
            db.Entry(contract).Property("OpportunityId").CurrentValue = opportunityId;
        }

        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Builds a recorded option contract with the fields the exposure read sums.</summary>
    /// <param name="contractId">Provider or internally assigned contract identifier; unique per opportunity.</param>
    /// <param name="optionType">Recorded option type ("Call" or "Put").</param>
    /// <param name="openInterest">Recorded open interest, the weight every Greek is multiplied by.</param>
    /// <param name="delta">Recorded delta.</param>
    /// <param name="strike">Recorded strike.</param>
    /// <param name="expiration">Recorded expiration.</param>
    /// <returns>A contract ready to append.</returns>
    public static OptionContract Option(
        string contractId,
        string optionType,
        long openInterest,
        decimal delta,
        decimal strike = 100m,
        DateTime? expiration = null) =>
        new()
        {
            ContractId = contractId,
            OptionType = optionType,
            Strike = strike,
            ExpirationDate = expiration ?? new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc),
            Bid = 1m,
            Ask = 1.2m,
            LastPrice = 1.1m,
            Volume = 100,
            OpenInterest = openInterest,
            ImpliedVolatility = 0.25m,
            Delta = delta,
            Gamma = 0.1m,
            Theta = -0.05m,
            Vega = 0.2m,
            Rho = 0.01m,
        };

    /// <summary>
    /// Ingests one FRED observation through the single write path, the way the macro connector delivers it: a series
    /// identifier names the payload and each observation carries a date and a value. Two opportunities ingesting the
    /// same observation is the case that used to record nothing for the second one (WI-0079).
    /// </summary>
    /// <param name="factory">Host with the production ingestion wiring.</param>
    /// <param name="opportunityId">Opportunity the observation is filed against.</param>
    /// <param name="seriesId">FRED series identifier, as the provider names it.</param>
    /// <param name="observationDate">Date the observation refers to.</param>
    /// <param name="value">Recorded value, as the provider publishes it (a string, not a number).</param>
    /// <returns>What the ingestion wrote.</returns>
    public static async Task<IngestionResult> IngestMacroObservationAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string seriesId,
        DateOnly observationDate,
        string value)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentException.ThrowIfNullOrWhiteSpace(seriesId);
        ArgumentNullException.ThrowIfNull(value);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        var payload = new ProviderResponse
        {
            ProviderId = "fred",
            Category = DataCategory.Macroeconomic,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.FredObservations,
            Symbol = seriesId,
            Payload = $$"""
                {
                  "observations": [
                    { "date": "{{observationDate:yyyy-MM-dd}}", "value": "{{value}}" }
                  ]
                }
                """,
            Provenance = new ProviderProvenance(
                "fred",
                "fred-observations-v1",
                "fred-public-domain-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };

        return await ingestion
            .IngestAsync(new IngestionRequest(payload, opportunityId), CancellationToken.None);
    }
    private static ProviderResponse ChartSeriesPayload(
        string symbol,
        IReadOnlyList<decimal> closes,
        DateTimeOffset? firstSessionOverride = null)
    {
        // 2025-11-01 as a first session unless the caller names one: consecutive daily timestamps, midnight UTC, which
        // is what the chart reader turns into TradingDate values.
        var firstSession = firstSessionOverride ?? new DateTimeOffset(2025, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var timestamps = string.Join(", ", Enumerable.Range(0, closes.Count)
            .Select(index => firstSession.AddDays(index).ToUnixTimeSeconds()));
        var prices = string.Join(", ", closes.Select(close => close.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));

        return new ProviderResponse
        {
            ProviderId = "yahoo",
            Category = DataCategory.MarketData,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.YahooDailyBars,
            Symbol = symbol,
            Payload = $$"""
                {
                  "chart": {
                    "result": [
                      {
                        "meta": { "symbol": "{{symbol}}" },
                        "timestamp": [ {{timestamps}} ],
                        "indicators": {
                          "quote": [
                            {
                              "open": [ {{prices}} ],
                              "high": [ {{prices}} ],
                              "low": [ {{prices}} ],
                              "close": [ {{prices}} ],
                              "volume": [ {{string.Join(", ", Enumerable.Repeat("1000000", closes.Count))}} ]
                            }
                          ],
                          "adjclose": [ { "adjclose": [ {{prices}} ] } ]
                        }
                      }
                    ],
                    "error": null
                  }
                }
                """,
            Provenance = new ProviderProvenance(
                "yahoo",
                "chart-v8-eod",
                "yahoo-public-terms-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };
    }

    /// <summary>Appends reported financial periods and one segment breakdown for an opportunity.</summary>
    /// <param name="factory">Host owning the persistence services.</param>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="periods">Periods to append, oldest first.</param>
    public static async Task AddFinancialsAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        params FinancialPeriod[] periods)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(periods);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        foreach (var period in periods)
        {
            db.FinancialPeriods.Add(period);

            // The financial tables carry a shadow foreign key and no navigation on the aggregate (the WAVE-1.2
            // trap), so the link is set on the entry rather than through a property.
            db.Entry(period).Property("OpportunityId").CurrentValue = opportunityId;
        }

        var segment = new SegmentPerformance
        {
            SegmentName = "Cloud",
            Revenue = 900_000_000m,
            GrowthPercent = 22.5m,
            KeyDrivers = "Enterprise AI adoption",
            NarrativeSummary = "Segment revenue grew on accelerated computing demand.",
        };

        db.SegmentPerformances.Add(segment);
        db.Entry(segment).Property("OpportunityId").CurrentValue = opportunityId;

        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>Builds a reported period with the facts the growth assertions read.</summary>
    /// <param name="periodEnd">Last day of the period.</param>
    /// <param name="revenue">Reported revenue.</param>
    /// <param name="grossMarginPercent">Reported gross margin.</param>
    /// <param name="eps">Reported earnings per share.</param>
    /// <param name="freeCashFlow">Reported free cash flow.</param>
    /// <returns>A period ready to append.</returns>
    public static FinancialPeriod Period(
        DateTime periodEnd,
        decimal revenue,
        decimal grossMarginPercent,
        decimal eps,
        decimal freeCashFlow) =>
        new()
        {
            FinancialPeriodId = Guid.NewGuid(),
            PeriodEndDate = periodEnd,
            FiscalQuarter = $"Q{((periodEnd.Month - 1) / 3) + 1}",
            FiscalYear = periodEnd.Year.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Revenue = revenue,
            GrossProfit = revenue * grossMarginPercent / 100m,
            GrossMarginPercent = grossMarginPercent,
            EPS = eps,
            FreeCashFlow = freeCashFlow,
        };

    /// <summary>
    /// Sets (or clears) the recorded exchange of an opportunity's security identity, so a suite can make a row visible or
    /// hidden without inventing a second ingestion path (<c>WI-0265</c>).
    /// </summary>
    /// <param name="factory">Host owning the persistence services.</param>
    /// <param name="opportunityId">Opportunity to change.</param>
    /// <param name="exchange">Exchange to record, or <c>null</c> to clear it.</param>
    public static async Task SetExchangeAsync(PiqWebApplicationFactory factory, Guid opportunityId, string? exchange)
    {
        ArgumentNullException.ThrowIfNull(factory);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();

        // The identity is an owned type, so it is changed through the aggregate rather than a set of its own.
        var opportunity = await db.Opportunities
            .FirstOrDefaultAsync(candidate => candidate.OpportunityId == opportunityId)
            .ConfigureAwait(false);

        if (opportunity is null)
        {
            return;
        }

        opportunity.Identity.Exchange = exchange ?? string.Empty;
        await db.SaveChangesAsync().ConfigureAwait(false);
    }

    /// <summary>Removes an opportunity and everything that hangs off it. Best effort: symbols are unique.</summary>
    /// <param name="factory">Host owning the persistence services.</param>
    /// <param name="symbol">Ticker of the opportunity to remove.</param>
    public static async Task DeleteAsync(PiqWebApplicationFactory factory, string symbol)
    {
        ArgumentNullException.ThrowIfNull(factory);

        try
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SqlServerDbContext>();
            var opportunity = await db.Opportunities
                .FirstOrDefaultAsync(candidate => candidate.Identity.Symbol == symbol, CancellationToken.None);

            if (opportunity is null)
            {
                return;
            }

            var search = scope.ServiceProvider.GetRequiredService<IKnowledgeSearchRepository>();
            await search.DeleteByOpportunityAsync(opportunity.OpportunityId, CancellationToken.None);

            db.Opportunities.Remove(opportunity);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Cleanup is best-effort: a failure here cannot corrupt a later assertion because every run uses new
            // symbols. It would only leave test rows behind.
        }
    }

    /// <summary>Creates an authenticated client for a local development identity.</summary>
    /// <param name="factory">Host to call.</param>
    /// <param name="userName">Local user name.</param>
    /// <param name="password">Local user password.</param>
    /// <returns>A client carrying both the application token and the bearer token.</returns>
    /// <summary>The symbol of the one visible opportunity the harness keeps for ambient list reads.</summary>
    public const string AmbientSymbol = "PIQAMBIENT";

    private static readonly System.Threading.SemaphoreSlim AmbientGate = new(1, 1);

    /// <summary>
    /// Ensures one opportunity that is a usable security exists. Several older suites read the list without creating a row
    /// of their own; <c>WI-0265</c> hides rows that are not securities, so those suites need a row that is one.
    /// </summary>
    /// <param name="factory">Host owning the ingestion service.</param>
    /// <returns>The ambient opportunity's identifier.</returns>
    public static async Task<Guid> EnsureAmbientVisibleAsync(PiqWebApplicationFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IOpportunityRepository>();

        if (await repository.FindBySymbolAsync(AmbientSymbol, CancellationToken.None).ConfigureAwait(false) is { } existing)
        {
            return existing.OpportunityId;
        }

        await AmbientGate.WaitAsync().ConfigureAwait(false);

        try
        {
            if (await repository.FindBySymbolAsync(AmbientSymbol, CancellationToken.None).ConfigureAwait(false) is { } raced)
            {
                return raced.OpportunityId;
            }

            return await CreateOpportunityAsync(factory, AmbientSymbol).ConfigureAwait(false);
        }
        finally
        {
            AmbientGate.Release();
        }
    }
    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        PiqWebApplicationFactory factory,
        string userName,
        string password)
    {
        ArgumentNullException.ThrowIfNull(factory);

        // WI-0265: a suite that reads the list without creating a row of its own still finds one visible security.
        await EnsureAmbientVisibleAsync(factory).ConfigureAwait(false);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(
            PiqSecurityHeaders.ApplicationToken,
            PiqWebApplicationFactory.ApplicationToken);

        var response = await client.PostAsJsonAsync(
            "/api/security/development-token",
            new { userName, password }).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<SecurityEndpoints.DevelopmentTokenResponse>()
            .ConfigureAwait(false);

        ArgumentNullException.ThrowIfNull(payload);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload.AccessToken);

        return client;
    }

    private static ProviderResponse ChartPayload(string symbol, decimal close) => new()
    {
        ProviderId = "yahoo",
        Category = DataCategory.MarketData,
        Format = ProviderPayloadFormat.Json,
        Dataset = ProviderDatasets.YahooDailyBars,
        Symbol = symbol,
        Payload = $$"""
            {
              "chart": {
                "result": [
                  {
                    "meta": { "symbol": "{{symbol}}" },
                    "timestamp": [ 1762992000, 1763078400 ],
                    "indicators": {
                      "quote": [
                        {
                          "open": [ 188.0, 189.0 ],
                          "high": [ 191.0, 192.0 ],
                          "low": [ 187.5, 188.5 ],
                          "close": [ 189.0, {{close}} ],
                          "volume": [ 1000000, 1200000 ]
                        }
                      ],
                      "adjclose": [ { "adjclose": [ 188.5, {{close}} ] } ]
                    }
                  }
                ],
                "error": null
              }
            }
            """,
        Provenance = new ProviderProvenance(
            "yahoo",
            "chart-v8-eod",
            "yahoo-public-terms-2026-11",
            DateTimeOffset.UtcNow,
            "integration-test"),
    };

    /// <summary>
    /// Builds a minimal XBRL company-facts payload: two fiscal years of revenue, gross profit, net income, diluted
    /// EPS, capex and operating cash flow, filed as a 10-K. Two years are needed because the read path's whole
    /// purpose is to compare them (WI-0020), and because a one-period payload cannot prove that.
    /// </summary>
    /// <summary>
    /// Ingests a company-facts payload that carries the balance sheet, so a suite can prove what happens when a
    /// statement row is re-read (<c>WI-0276</c>). One annual period per call.
    /// </summary>
    /// <param name="factory">Host owning the ingestion service.</param>
    /// <param name="opportunityId">Opportunity the statements belong to.</param>
    /// <param name="symbol">Ticker the payload is filed under.</param>
    /// <param name="periodEnd">Period end the facts are stamped with.</param>
    /// <param name="assets">Total assets.</param>
    /// <param name="liabilities">Total liabilities.</param>
    /// <param name="debt">Long-term debt.</param>
    /// <param name="cash">Cash and equivalents.</param>
    /// <param name="depreciation">Depreciation and amortisation.</param>
    /// <param name="shares">Shares outstanding.</param>
    /// <returns>What the ingestion wrote.</returns>
    public static async Task<IngestionResult> IngestBalanceSheetFactsAsync(
        PiqWebApplicationFactory factory,
        Guid opportunityId,
        string symbol,
        DateTime periodEnd,
        decimal assets,
        decimal liabilities,
        decimal debt,
        decimal cash,
        decimal depreciation,
        decimal shares)
    {
        ArgumentNullException.ThrowIfNull(factory);

        using var scope = factory.Services.CreateScope();
        var ingestion = scope.ServiceProvider.GetRequiredService<ICanonicalIngestionService>();

        return await ingestion
            .IngestAsync(
                new IngestionRequest(BalanceSheetPayload(symbol, periodEnd, assets, liabilities, debt, cash, depreciation, shares), opportunityId),
                CancellationToken.None);
    }

    private static ProviderResponse BalanceSheetPayload(
        string symbol,
        DateTime periodEnd,
        decimal assets,
        decimal liabilities,
        decimal debt,
        decimal cash,
        decimal depreciation,
        decimal shares)
    {
        var end = periodEnd.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        return new ProviderResponse
        {
            ProviderId = "sec-edgar",
            Category = DataCategory.FinancialStatements,
            Format = ProviderPayloadFormat.Json,
            Dataset = ProviderDatasets.SecCompanyFacts,
            Symbol = symbol,
            Payload = $$"""
                {
                  "cik": 320193,
                  "entityName": "{{symbol}} Holdings",
                  "facts": {
                    "us-gaap": {
                      "Revenues": { "units": { "USD": [ { "end": "{{end}}", "val": 1000, "fy": 2025, "fp": "FY", "form": "10-K" } ] } },
                      "Assets": { "units": { "USD": [ { "end": "{{end}}", "val": {{assets}}, "form": "10-K" } ] } },
                      "Liabilities": { "units": { "USD": [ { "end": "{{end}}", "val": {{liabilities}}, "form": "10-K" } ] } },
                      "LongTermDebtNoncurrent": { "units": { "USD": [ { "end": "{{end}}", "val": {{debt}}, "form": "10-K" } ] } },
                      "CashAndCashEquivalentsAtCarryingValue": { "units": { "USD": [ { "end": "{{end}}", "val": {{cash}}, "form": "10-K" } ] } },
                      "DepreciationDepletionAndAmortization": { "units": { "USD": [ { "end": "{{end}}", "val": {{depreciation}}, "form": "10-K" } ] } },
                      "CommonStockSharesOutstanding": { "units": { "shares": [ { "end": "{{end}}", "val": {{shares}}, "form": "10-K" } ] } }
                    }
                  }
                }
                """,
            Provenance = new ProviderProvenance(
                "sec-edgar",
                "companyfacts-v1",
                "sec-edgar-public-terms-2026-11",
                DateTimeOffset.UtcNow,
                "integration-test"),
        };
    }

    private static ProviderResponse CompanyFactsPayload(
        string symbol,
        decimal currentRevenue,
        decimal priorRevenue) => new()
    {
        ProviderId = "sec-edgar",
        Category = DataCategory.FinancialStatements,
        Format = ProviderPayloadFormat.Json,
        Dataset = ProviderDatasets.SecCompanyFacts,
        Symbol = symbol,
        Payload = $$"""
            {
              "cik": 320193,
              "entityName": "{{symbol}} Holdings",
              "facts": {
                "us-gaap": {
                  "Revenues": {
                    "units": {
                      "USD": [
                        { "end": "2024-09-28", "val": {{priorRevenue}}, "fy": 2024, "fp": "FY", "form": "10-K", "filed": "2024-11-01" },
                        { "end": "2025-09-27", "val": {{currentRevenue}}, "fy": 2025, "fp": "FY", "form": "10-K", "filed": "2025-10-31" }
                      ]
                    }
                  },
                  "GrossProfit": {
                    "units": {
                      "USD": [
                        { "end": "2024-09-28", "val": {{priorRevenue * 0.45m}}, "fy": 2024, "fp": "FY", "form": "10-K" },
                        { "end": "2025-09-27", "val": {{currentRevenue * 0.50m}}, "fy": 2025, "fp": "FY", "form": "10-K" }
                      ]
                    }
                  },
                  "NetIncomeLoss": {
                    "units": {
                      "USD": [
                        { "end": "2024-09-28", "val": {{priorRevenue * 0.20m}}, "fy": 2024, "fp": "FY", "form": "10-K" },
                        { "end": "2025-09-27", "val": {{currentRevenue * 0.24m}}, "fy": 2025, "fp": "FY", "form": "10-K" }
                      ]
                    }
                  },
                  "EarningsPerShareDiluted": {
                    "units": {
                      "USD/shares": [
                        { "end": "2024-09-28", "val": 4.00, "fy": 2024, "fp": "FY", "form": "10-K" },
                        { "end": "2025-09-27", "val": 5.00, "fy": 2025, "fp": "FY", "form": "10-K" }
                      ]
                    }
                  },
                  "PaymentsToAcquirePropertyPlantAndEquipment": {
                    "units": {
                      "USD": [
                        { "end": "2024-09-28", "val": 10000000, "fy": 2024, "fp": "FY", "form": "10-K" },
                        { "end": "2025-09-27", "val": 12000000, "fy": 2025, "fp": "FY", "form": "10-K" }
                      ]
                    }
                  },
                  "NetCashProvidedByUsedInOperatingActivities": {
                    "units": {
                      "USD": [
                        { "end": "2024-09-28", "val": {{priorRevenue * 0.26m}}, "fy": 2024, "fp": "FY", "form": "10-K" },
                        { "end": "2025-09-27", "val": {{currentRevenue * 0.28m}}, "fy": 2025, "fp": "FY", "form": "10-K" }
                      ]
                    }
                  }
                }
              }
            }
            """,
        Provenance = new ProviderProvenance(
            "sec-edgar",
            "companyfacts-v1",
            "sec-edgar-public-terms-2026-11",
            DateTimeOffset.UtcNow,
            "integration-test"),
    };
}


