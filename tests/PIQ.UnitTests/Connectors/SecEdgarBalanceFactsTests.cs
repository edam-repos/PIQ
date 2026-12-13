using PIQ.Domain.Connectors;
using PIQ.Infrastructure.Connectors;
using PIQ.Infrastructure.Connectors.Normalization;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins <c>WAVE-4.2</c> and <c>DEC-174</c>: the seven statement facts a valuation reads are mapped from the filing, the
/// debt figure is the sum of what the filer reports, an absent fact stays <c>null</c> rather than becoming a filed zero, and
/// a foreign private issuer's <c>ifrs-full</c> payload is read at all — which is what a <c>20-F</c> filer files.
/// </summary>
public sealed class SecEdgarBalanceFactsTests
{
    [Fact]
    public void TheSevenFactsAreMappedAndTheDebtIsTheSumOfWhatWasFiled()
    {
        const string payload = """
            {
              "entityName": "Test Holdings",
              "facts": {
                "us-gaap": {
                  "Revenues": { "units": { "USD": [ { "end": "2026-06-30", "val": 1000, "fy": 2026, "fp": "FY", "form": "10-K" } ] } },
                  "Assets": { "units": { "USD": [ { "end": "2026-06-30", "val": 4000, "form": "10-K" } ] } },
                  "Liabilities": { "units": { "USD": [ { "end": "2026-06-30", "val": 2500, "form": "10-K" } ] } },
                  "LongTermDebtNoncurrent": { "units": { "USD": [ { "end": "2026-06-30", "val": 900, "form": "10-K" } ] } },
                  "LongTermDebtCurrent": { "units": { "USD": [ { "end": "2026-06-30", "val": 100, "form": "10-K" } ] } },
                  "CashAndCashEquivalentsAtCarryingValue": { "units": { "USD": [ { "end": "2026-06-30", "val": 500, "form": "10-K" } ] } },
                  "DepreciationDepletionAndAmortization": { "units": { "USD": [ { "end": "2026-06-30", "val": 300, "form": "10-K" } ] } },
                  "CommonStockSharesOutstanding": { "units": { "shares": [ { "end": "2026-06-30", "val": 7500000, "form": "10-K" } ] } },
                  "CommonStockDividendsPerShareDeclared": { "units": { "USD/shares": [ { "end": "2026-06-30", "val": 0.83, "form": "10-K" } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(4000m, period.TotalAssets);
        Assert.Equal(2500m, period.TotalLiabilities);
        Assert.Equal(1_000m, period.TotalDebt);
        Assert.Equal(500m, period.CashAndEquivalents);
        Assert.Equal(300m, period.DepreciationAndAmortization);
        Assert.Equal(7_500_000m, period.SharesOutstanding);
        Assert.Equal(0.83m, period.DividendsPerShare);
    }

    [Fact]
    public void AFactTheFilingDoesNotCarryStaysNullRatherThanBecomingZero()
    {
        const string payload = """
            {
              "entityName": "Test Holdings",
              "facts": {
                "us-gaap": {
                  "Revenues": { "units": { "USD": [ { "end": "2026-06-30", "val": 1000, "fy": 2026, "fp": "FY", "form": "10-K" } ] } },
                  "Assets": { "units": { "USD": [ { "end": "2026-06-30", "val": 4000, "form": "10-K" } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(4000m, period.TotalAssets);
        Assert.Null(period.TotalLiabilities);
        Assert.Null(period.TotalDebt);
        Assert.Null(period.CashAndEquivalents);
        Assert.Null(period.DepreciationAndAmortization);
        Assert.Null(period.SharesOutstanding);
        Assert.Null(period.DividendsPerShare);
    }

    [Fact]
    public void AForeignPrivateIssuersIfrsFactsAreReadAtAll()
    {
        // No us-gaap block: the shape of a 20-F filer's payload, which the reader refused entirely before WAVE-4.2.
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ { "end": "2026-12-31", "val": 90, "form": "20-F" } ] } },
                  "Assets": { "units": { "USD": [ { "end": "2026-12-31", "val": 500, "form": "20-F" } ] } },
                  "Liabilities": { "units": { "USD": [ { "end": "2026-12-31", "val": 200, "form": "20-F" } ] } },
                  "CashAndCashEquivalents": { "units": { "USD": [ { "end": "2026-12-31", "val": 120, "form": "20-F" } ] } },
                  "BorrowingsNoncurrent": { "units": { "USD": [ { "end": "2026-12-31", "val": 60, "form": "20-F" } ] } },
                  "NumberOfSharesOutstanding": { "units": { "shares": [ { "end": "2026-12-31", "val": 5, "form": "20-F" } ] } }
                }
              }
            }
            """;

        var outcome = new SecEdgarPayloadReader().Read(Payload(payload));
        var period = Assert.Single(outcome.FinancialPeriods);

        Assert.Equal(500m, period.TotalAssets);
        Assert.Equal(200m, period.TotalLiabilities);
        Assert.Equal(60m, period.TotalDebt);
        Assert.Equal(120m, period.CashAndEquivalents);
        Assert.Equal(5m, period.SharesOutstanding);
    }

    [Fact]
    public void TheIfrsBorrowingsConceptsSumIntoTotalDebt()
    {
        // TSM's names, read from its stored payload rather than guessed (WI-0277).
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ { "end": "2025-12-31", "val": 90, "form": "20-F" } ] } },
                  "LongtermBorrowings": { "units": { "USD": [ { "end": "2025-12-31", "val": 900, "form": "20-F" } ] } },
                  "CurrentPortionOfLongtermBorrowings": { "units": { "USD": [ { "end": "2025-12-31", "val": 100, "form": "20-F" } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(1_000m, period.TotalDebt);
    }

    [Fact]
    public void TheIfrsSplitDepreciationAndAmortisationAreSummed()
    {
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ { "end": "2025-12-31", "val": 90, "form": "20-F" } ] } },
                  "DepreciationExpense": { "units": { "USD": [ { "end": "2025-12-31", "val": 300, "form": "20-F" } ] } },
                  "AmortisationExpense": { "units": { "USD": [ { "end": "2025-12-31", "val": 50, "form": "20-F" } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(350m, period.DepreciationAndAmortization);
    }

    [Fact]
    public void TheTradedCurrencyWinsWhenOneFactCarriesTwo()
    {
        // A foreign private issuer reports in its functional currency and adds a convenience translation; storing TWD
        // beside a USD price is a record nothing downstream could detect (WI-0277).
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "TWD": [ { "end": "2025-12-31", "val": 3000, "form": "20-F" } ], "USD": [ { "end": "2025-12-31", "val": 90, "form": "20-F" } ] } },
                  "Assets": { "units": { "TWD": [ { "end": "2025-12-31", "val": 16500, "form": "20-F" } ], "USD": [ { "end": "2025-12-31", "val": 500, "form": "20-F" } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(90m, period.Revenue);
        Assert.Equal(500m, period.TotalAssets);
    }

    [Fact]
    public void TheIfrsOperatingResultFeedsTheSameFlowAsTheUsGaapOne()
    {
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ { "end": "2025-12-31", "val": 90, "form": "20-F" } ] } },
                  "ProfitLossFromOperatingActivities": { "units": { "USD": [ { "end": "2025-12-31", "val": 40, "form": "20-F" } ] } }
                }
              }
            }
            """;

        // A missing operating result used to read as zero, which made EBITDA equal to depreciation alone (WI-0277).
        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(40m, period.OperatingIncome);
    }

    [Fact]
    public void AForeignFilersCoverPageShareCountIsRead()
    {
        // TSM reports no statement-level share concept at all; its count is on the cover, in the dei block (WI-0278).
        const string payload = """
            {
              "entityName": "Test Semiconductor",
              "facts": {
                "ifrs-full": {
                  "Revenue": { "units": { "USD": [ { "end": "2025-12-31", "val": 90, "form": "20-F" } ] } }
                },
                "dei": {
                  "EntityCommonStockSharesOutstanding": { "units": { "shares": [ { "end": "2025-12-31", "val": 25932 }, { "end": "2024-12-31", "val": 25000 } ] } }
                }
              }
            }
            """;

        var period = Assert.Single(new SecEdgarPayloadReader().Read(Payload(payload)).FinancialPeriods);

        Assert.Equal(25_932m, period.SharesOutstanding);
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
