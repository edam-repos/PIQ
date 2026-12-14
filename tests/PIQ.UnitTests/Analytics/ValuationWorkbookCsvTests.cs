using PIQ.Application.Analytics;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-4.12</c> (<c>WI-0264</c>): the workbook's CSV form — one header, the sections in their fixed order, the quoting a
/// spreadsheet reads, and two writes of the same rows producing the same bytes.
/// </summary>
public sealed class ValuationWorkbookCsvTests
{
    [Fact]
    public void TheHeaderComesFirstAndTheSectionsKeepTheirOrder()
    {
        var csv = ValuationWorkbookCsv.Write(Workbook());
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Section,Item,Value,Unit,Source,AsOf", lines[0]);
        Assert.StartsWith("Summary,", lines[1], StringComparison.Ordinal);
        Assert.Equal("Sources", lines[^1].Split(',')[0]);
        Assert.EndsWith("\n", csv, StringComparison.Ordinal);
    }

    [Fact]
    public void AFieldWithACommaAQuoteOrALineBreakIsQuotedAndItsQuotesAreDoubled()
    {
        Assert.Equal("plain", ValuationWorkbookCsv.Escape("plain"));
        Assert.Equal("\"a,b\"", ValuationWorkbookCsv.Escape("a,b"));
        Assert.Equal("\"he said \"\"no\"\"\"", ValuationWorkbookCsv.Escape("he said \"no\""));
        Assert.Equal("\"two\nlines\"", ValuationWorkbookCsv.Escape("two\nlines"));
        Assert.Equal(string.Empty, ValuationWorkbookCsv.Escape(null));
    }

    [Fact]
    public void TwoWritesOfTheSameRowsAreTheSameBytes()
    {
        var workbook = Workbook();

        Assert.Equal(ValuationWorkbookCsv.Write(workbook), ValuationWorkbookCsv.Write(workbook));
        Assert.Contains("Summary,Symbol,PIQX,,the canonical opportunity,", ValuationWorkbookCsv.Write(workbook), StringComparison.Ordinal);
    }

    private static ValuationWorkbook Workbook() =>
        new(
            "PIQX-valuation-20261214-120000.csv",
            [
                new("Summary", "Symbol", "PIQX", null, "the canonical opportunity", null),
                new("Inputs", "Revenue", "800", null, "statement / recorded", "2026-06-30"),
                new("Peers", "WING P/E", "31.25", "multiple", "Company filings, FY2026", "2026-11-30"),
                new("Scenarios", "Base probability", "0.5", "fraction", "the authored set", "version 1"),
                new("Calculations", "Base PeerMultiples", "900", "per share", "P/E — weight 0.4", "2026-12-14 12:00"),
                new("Sources", "Assessment", "b181ab73-9811-493b-ac52-69cb6314fc6d", null, "the recorded row", "2026-12-14 12:00"),
            ]);
}
