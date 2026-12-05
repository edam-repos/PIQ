using PIQ.Domain.Connectors;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins the SEC period mapping that the first configured refresh exposed (<c>WI-0210</c>): a company-facts payload repeats an
/// end date under different fiscal labels, and the row's deterministic identity is built from that date alone — so the reader
/// must merge those facts into one period instead of producing two rows with one key, which EF refuses to attach.
/// </summary>
public sealed class SecEdgarPayloadReaderTests
{
    private const string RepeatedPeriodPayload = """
        {
          "cik": 320193,
          "entityName": "Test Holdings",
          "facts": {
            "us-gaap": {
              "Revenues": {
                "units": {
                  "USD": [
                    { "end": "2026-06-30", "val": 1000, "fy": 2026, "fp": "FY", "form": "10-K", "filed": "2026-08-01" },
                    { "end": "2026-06-30", "val": 1200, "fy": 2026, "fp": "Q4", "form": "10-K", "filed": "2026-09-01" }
                  ]
                }
              },
              "GrossProfit": {
                "units": {
                  "USD": [
                    { "end": "2026-06-30", "val": 500, "form": "10-K" },
                    { "end": "2026-06-30", "val": 600, "form": "10-K" }
                  ]
                }
              }
            }
          }
        }
        """;

    [Fact]
    public void ARepeatedEndDateBecomesOnePeriodCarryingTheMostRecentlyFiledFacts()
    {
        var reader = new SecEdgarPayloadReader();
        var outcome = reader.Read(Payload(RepeatedPeriodPayload));

        var period = Assert.Single(outcome.FinancialPeriods);
        Assert.Equal(new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc), period.PeriodEndDate);

        // The later filing wins, which is the reader's documented rule; one period means one deterministic key.
        Assert.Equal(1200m, period.Revenue);
        Assert.Equal(600m, period.GrossProfit);
        Assert.Equal("2026", period.FiscalYear);
        Assert.Equal("Q4", period.FiscalQuarter);
    }

    private static ProviderResponse Payload(string json) => new()
    {
        ProviderId = SecEdgarConnector.ProviderId,
        Category = DataCategory.FinancialStatements,
        Format = ProviderPayloadFormat.Json,
        Dataset = ProviderDatasets.SecCompanyFacts,
        Symbol = "TEST",
        Payload = json,
        Provenance = new ProviderProvenance(
            SecEdgarConnector.ProviderId,
            "companyfacts-v1",
            "sec-edgar-public-terms-2026-11",
            DateTimeOffset.UtcNow,
            "unit-test"),
    };
}
