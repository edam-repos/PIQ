using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins how a recorded event becomes a readable timeline entry (<c>WAVE-3.49</c>, <c>WI-0230</c>): the headline says what the form means,
/// the sentence says when it was filed, the identifiers move under a disclosure, and an impact nobody measured says so instead of
/// printing "Unclassified".
/// </summary>
public sealed class FilingEventTimelineTests
{
    // The exact payload the lead saw: an 8-K recorded before the enrichment existed.
    // The exact live payload for MSFT (outer event type CorporateEvent, the filing inside the payload), as recorded before the
    // enrichment existed.
    private const string LegacyPayload = """
        {
          "title": "8-K filed 2026-11-05",
          "symbol": "MSFT",
          "dataset": "filings-index",
          "impacts": { "risk": 0, "confidence": 0, "expectation": 0 },
          "summary": "SEC EDGAR filing 8-K (8-K) received 2026-11-05; accession 0001193125-26-448357; primary document d177209d8k.htm.",
          "eventDate": "2026-11-05",
          "eventType": "Filing",
          "eventClass": "CorporateEvent"
        }
        """;

    private const string EnrichedPayload = """
        {
          "title": "8-K — Current report (material event)",
          "summary": "Microsoft Corporation filed a current report (8-K) on 5 Nov 2026. It covers 2.02 Results of operations and financial condition; 9.01 Financial statements and exhibits.",
          "classification": "Unclassified",
          "form": "8-K",
          "formLabel": "Current report (material event)",
          "items": "2.02, 9.01",
          "company": "Microsoft Corporation",
          "accession": "0001193125-26-448357",
          "primaryDocument": "d177209d8k.htm",
          "filingUrl": "https://www.sec.gov/Archives/edgar/data/789019/000119312526448357/d177209d8k.htm"
        }
        """;

    [Fact]
    public void AFilingRecordedBeforeTheEnrichmentStillReads()
    {
        var entry = Build(EventType("CorporateEvent", LegacyPayload));

        Assert.Equal("8-K — Current report (material event)", entry.Title);
        Assert.Equal("A current report (8-K) was filed on 5 Nov 2026.", entry.Detail);
        Assert.Equal("Impact not yet measured.", entry.Impact);
        Assert.True(entry.DateOnly);

        // The identifiers are preserved, but under the details line rather than in the sentence.
        Assert.Contains("accession 0001193125-26-448357", entry.Details, StringComparison.Ordinal);
        Assert.Contains("document d177209d8k.htm", entry.Details, StringComparison.Ordinal);
        Assert.Contains("items were not recorded in this capture", entry.Details, StringComparison.Ordinal);

        Assert.DoesNotContain("Unclassified", entry.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Unclassified", entry.Impact, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SEC EDGAR filing 8-K", entry.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnrichedFilingCarriesItsFormItsItemsAndItsLink()
    {
        var entry = Build(EventType("CorporateEvent", EnrichedPayload));

        Assert.Equal("8-K — Current report (material event)", entry.Title);
        Assert.Equal("Microsoft Corporation filed a current report (8-K) on 5 Nov 2026.", entry.Detail);

        Assert.Contains("Current report (material event)", entry.Chips!);
        Assert.Contains("2.02 Results of operations and financial condition", entry.Chips!);
        Assert.Contains("9.01 Financial statements and exhibits", entry.Chips!);

        Assert.Equal("https://www.sec.gov/Archives/edgar/data/789019/000119312526448357/d177209d8k.htm", entry.Link);
        Assert.DoesNotContain("items were not recorded", entry.Details!, StringComparison.Ordinal);
    }

    [Fact]
    public void AMeasuredImpactIsReportedAsClassified()
    {
        const string payload = """
            { "title": "Guidance lowered", "summary": "The company lowered guidance.", "classification": "Material" }
            """;

        var entry = Build(EventType("GuidanceChange", payload));

        Assert.Equal("Classified Material.", entry.Impact);
        Assert.Equal("Guidance lowered", entry.Title);
    }

    private static PiqTimelineEntry Build(RecordedEventMetadata recorded) =>
        Assert.Single(PiqTimeline.Build([recorded], null, null));

    private static RecordedEventMetadata EventType(string eventType, string payload) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        eventType,
        new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc),
        "sec-edgar",
        JsonDocument.Parse(payload).RootElement.Clone(),
        PayloadParsed: true,
        CreatedAt: new DateTime(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc));
}
