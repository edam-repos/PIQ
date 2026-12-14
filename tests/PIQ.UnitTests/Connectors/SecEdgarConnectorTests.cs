using PIQ.Domain.Connectors;
using PIQ.Domain.Content;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// SEC EDGAR is the platform's primary-source provider: statements come from company facts, segment revenue
/// from the XBRL instance document, and filings from the submissions index. These tests pin that mapping and
/// the ticker-to-CIK resolution it depends on (PIQ 07 §4).
/// </summary>
public sealed class SecEdgarConnectorTests
{
    private const string TickerMapPayload = """
        {
          "0": { "cik_str": 320193, "ticker": "AAPL", "title": "Apple Inc." }
        }
        """;

    private const string CompanyFactsPayload = """
        {
          "cik": 320193,
          "entityName": "Apple Inc.",
          "facts": {
            "us-gaap": {
              "Revenues": {
                "units": {
                  "USD": [
                    { "end": "2024-09-28", "val": 391035000000, "fy": 2024, "fp": "FY", "form": "10-K", "filed": "2024-11-01" }
                  ]
                }
              },
              "GrossProfit": {
                "units": {
                  "USD": [
                    { "end": "2024-09-28", "val": 180683000000, "fy": 2024, "fp": "FY", "form": "10-K" }
                  ]
                }
              },
              "NetIncomeLoss": {
                "units": {
                  "USD": [
                    { "end": "2024-09-28", "val": 93736000000, "fy": 2024, "fp": "FY", "form": "10-K" }
                  ]
                }
              },
              "EarningsPerShareDiluted": {
                "units": {
                  "USD/shares": [
                    { "end": "2024-09-28", "val": 6.08, "fy": 2024, "fp": "FY", "form": "10-K" }
                  ]
                }
              },
              "PaymentsToAcquirePropertyPlantAndEquipment": {
                "units": {
                  "USD": [
                    { "end": "2024-09-28", "val": 9447000000, "fy": 2024, "fp": "FY", "form": "10-K" }
                  ]
                }
              },
              "NetCashProvidedByUsedInOperatingActivities": {
                "units": {
                  "USD": [
                    { "end": "2024-09-28", "val": 118254000000, "fy": 2024, "fp": "FY", "form": "10-K" }
                  ]
                }
              }
            }
          }
        }
        """;

    private const string SubmissionsPayload = """
        {
          "cik": "320193",
          "name": "Apple Inc.",
          "filings": {
            "recent": {
              "accessionNumber": [ "0000320193-24-000123", "0000320193-24-000124" ],
              "filingDate": [ "2024-11-01", "2024-08-02" ],
              "form": [ "10-K", "8-K" ],
              "primaryDocument": [ "aapl-20240928.htm", "aapl-8k.htm" ],
              "primaryDocDescription": [ "10-K", "Current report" ]
            }
          }
        }
        """;

    private const string SegmentInstancePayload = """
        <?xml version="1.0" encoding="utf-8"?>
        <xbrl xmlns="http://www.xbrl.org/2003/instance"
              xmlns:us-gaap="http://fasb.org/us-gaap/2024"
              xmlns:xbrldi="http://xbrl.org/2006/xbrldi"
              xmlns:aapl="http://www.apple.com/20240928">
          <context id="c-iphone">
            <entity><identifier scheme="http://www.sec.gov/CIK">0000320193</identifier></entity>
            <period><startDate>2023-10-01</startDate><endDate>2024-09-28</endDate></period>
            <scenario>
              <xbrldi:explicitMember dimension="us-gaap:StatementBusinessSegmentsAxis">aapl:IphoneMember</xbrldi:explicitMember>
            </scenario>
          </context>
          <context id="c-services">
            <entity><identifier scheme="http://www.sec.gov/CIK">0000320193</identifier></entity>
            <period><startDate>2023-10-01</startDate><endDate>2024-09-28</endDate></period>
            <scenario>
              <xbrldi:explicitMember dimension="us-gaap:StatementBusinessSegmentsAxis">aapl:ServicesMember</xbrldi:explicitMember>
            </scenario>
          </context>
          <us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax contextRef="c-iphone" unitRef="USD" decimals="-6">201183000000</us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax>
          <us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax contextRef="c-services" unitRef="USD" decimals="-6">96169000000</us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax>
        </xbrl>
        """;

    [Fact]
    public async Task GetFinancialStatements_ResolvesTheCikThenMapsCompanyFacts()
    {
        var http = new StubProviderHttpClient()
            .Enqueue(TickerMapPayload)
            .Enqueue(CompanyFactsPayload);
        var connector = new SecEdgarConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetFinancialStatementsAsync(
            new FinancialStatementRequest(new SecurityLookup("AAPL")),
            CancellationToken.None);
        var outcome = new SecEdgarPayloadReader().Read(response);

        Assert.Equal("https://sec.test/files/company_tickers.json", http.RequestedUris[0]);
        Assert.Equal("https://sec.test/api/xbrl/companyfacts/CIK0000320193.json", http.RequestedUris[1]);
        Assert.Equal("PIQ.Tests contact@example.com", http.RequestedHeaders[0]!["User-Agent"]);

        Assert.Equal(ProviderDatasets.SecCompanyFacts, response.Dataset);
        Assert.Equal("AAPL", response.Symbol);
        Assert.Equal(DataCategory.FinancialStatements, response.Category);

        var period = Assert.Single(outcome.FinancialPeriods);
        Assert.Equal(new DateTime(2024, 9, 28, 0, 0, 0, DateTimeKind.Utc), period.PeriodEndDate);
        Assert.Equal("FY", period.FiscalQuarter);
        Assert.Equal("2024", period.FiscalYear);
        Assert.Equal(391035000000m, period.Revenue);
        Assert.Equal(180683000000m, period.GrossProfit);
        Assert.Equal(93736000000m, period.NetIncome);
        Assert.Equal(6.08m, period.EPS);
        Assert.Equal(210352000000m, period.COGS);
        Assert.Equal(118254000000m - 9447000000m, period.FreeCashFlow);
        Assert.Equal(180683000000m / 391035000000m * 100m, period.GrossMarginPercent);
        Assert.NotNull(outcome.RawPayload);
        Assert.Equal(ContentArtifactCategory.ProviderPayload, outcome.RawPayload!.Category);
    }

    [Fact]
    public async Task GetSegmentPerformance_MapsSegmentRevenueFromTheXbrlInstance()
    {
        var http = new StubProviderHttpClient()
            .Enqueue(TickerMapPayload)
            // Latest statement accession, then the filing index, then the instance document.
            .Enqueue(SubmissionsPayload)
            .Enqueue("""{ "directory": { "item": [ { "name": "aapl-20240928_cal.xml" }, { "name": "aapl-20240928.xml" } ] } }""")
            .Enqueue(SegmentInstancePayload);
        var connector = new SecEdgarConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetSegmentPerformanceAsync(
            new FinancialStatementRequest(new SecurityLookup("AAPL")),
            CancellationToken.None);
        var outcome = new SecEdgarPayloadReader().Read(response);

        Assert.Equal(ProviderPayloadFormat.Xbrl, response.Format);
        Assert.Equal(ProviderDatasets.SecSegmentInstance, response.Dataset);
        Assert.Equal(2, outcome.SegmentPerformances.Count);

        // Ordered by revenue, largest first, and the "Member" suffix is stripped for readability.
        Assert.Equal("Iphone", outcome.SegmentPerformances[0].SegmentName);
        Assert.Equal(201183000000m, outcome.SegmentPerformances[0].Revenue);
        Assert.Equal("Services", outcome.SegmentPerformances[1].SegmentName);
    }

    [Fact]
    public async Task GetCorporateActions_MapsTheSubmissionsIndexToOneEventPerFiledForm()
    {
        var http = new StubProviderHttpClient()
            .Enqueue(TickerMapPayload)
            .Enqueue(SubmissionsPayload);
        var connector = new SecEdgarConnector(
            TestConnectorOptions.Create(),
            http,
            new FixedTimeProvider());

        var response = await connector.GetCorporateActionsAsync(
            new CorporateActionRequest(new SecurityLookup("AAPL"), new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31)),
            CancellationToken.None);
        var outcome = new SecEdgarPayloadReader().Read(response);

        Assert.Equal(DataCategory.Filings, response.Category);
        Assert.Equal(2, outcome.CorporateEvents.Count);
        Assert.Equal("Filing", outcome.CorporateEvents[0].EventType);
        // WAVE-3.49 (WI-0230): the headline says what the form means; the date is in the summary sentence.
        Assert.Equal("10-K — Annual report", outcome.CorporateEvents[0].Title);
        Assert.Contains("filed a annual report", outcome.CorporateEvents[0].Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, outcome.SearchDocuments.Count);
        Assert.Contains(
            "https://www.sec.gov/Archives/edgar/data/320193/000032019324000123/aapl-20240928.htm",
            outcome.SearchDocuments[0].SourceUri,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnconfiguredConnector_ExplainsWhichSettingIsMissing()
    {
        var connector = new SecEdgarConnector(
            TestConnectorOptions.Create(secUserAgent: null),
            new StubProviderHttpClient(),
            new FixedTimeProvider());

        Assert.False(connector.IsConfigured);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => connector.GetFinancialStatementsAsync(
            new FinancialStatementRequest(new SecurityLookup("AAPL")),
            CancellationToken.None));

        Assert.Contains("PIQ:Connectors:Sec:UserAgent", exception.Message, StringComparison.Ordinal);
        Assert.Contains("SEC_USER_AGENT", exception.Message, StringComparison.Ordinal);
    }
}
