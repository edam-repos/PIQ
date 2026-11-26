using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the two explorer projections (<c>WI-0044</c>, <c>DEC-089</c>, <c>DEC-093</c>, <c>DEC-094</c>): the screening grid
/// shows the recorded page's columns and moves only those, and the memory search projects the served ranking and turns its
/// highlighted snips into text — never into markup.
/// </summary>
public sealed class PiqExplorerPayloadTests
{
    [Fact]
    public void NoRecordedPageProducesNoScreeningRow()
    {
        Assert.Empty(PiqScreeningGrid.From(null));
        Assert.Empty(PiqScreeningGrid.From(new OpportunityPage([], 0, 0, PiqScreeningGrid.DefaultPageSize)));
    }

    [Fact]
    public void EveryRecordedOpportunityBecomesExactlyOneRowInTheRoutesOrder()
    {
        var page = Page(
            Opportunity("ZZZ", health: 40m),
            Opportunity("AAA", health: 90m));

        var rows = PiqScreeningGrid.From(page);

        Assert.Equal(2, rows.Count);
        Assert.Equal("ZZZ", rows[0].Symbol);
        Assert.Equal("AAA", rows[1].Symbol);
    }

    [Fact]
    public void EveryRowValueIsTheRecordedValueAndNothingIsDerived()
    {
        var opportunity = Opportunity(
            "PIQX",
            health: 61.5m,
            confidence: 72.25m,
            predictability: 33m,
            assumptions: 4,
            risks: 2,
            catalysts: 3,
            review: true,
            assessedOn: new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));

        var row = Assert.Single(PiqScreeningGrid.From(Page(opportunity)));

        Assert.Equal(opportunity.OpportunityId, row.OpportunityId);
        Assert.Equal("PIQX", row.Symbol);
        Assert.Equal("PIQ Example Corp", row.CompanyName);
        Assert.Equal("Technology", row.Sector);
        Assert.Equal("Software", row.Industry);
        Assert.Equal(61.5m, row.ThesisHealth);
        Assert.Equal(72.25m, row.Confidence);
        Assert.Equal(33m, row.Predictability);
        Assert.Equal(4, row.AssumptionCount);
        Assert.Equal(2, row.RiskCount);
        Assert.Equal(3, row.CatalystCount);
        Assert.True(row.RequiresHumanReview);
        Assert.Equal(new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc), row.LastHealthAssessmentAt);
    }

    [Fact]
    public void TheLifecycleStateTravelsAsItsRecordedName()
    {
        var row = Assert.Single(PiqScreeningGrid.From(Page(Opportunity("PIQX"))));

        Assert.Equal(nameof(ThesisLifecycleState.Monitored), row.Lifecycle);
    }

    [Fact]
    public void AThesisThatWasNeverAssessedCarriesNoAssessmentDate()
    {
        var row = Assert.Single(PiqScreeningGrid.From(Page(Opportunity("PIQX", assessedOn: null))));

        Assert.Null(row.LastHealthAssessmentAt);
    }

    [Fact]
    public void ABlankFilterKeepsEveryRecordedRow()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("AAA"), Opportunity("BBB")));

        Assert.Equal(2, PiqScreeningGrid.Filter(rows, null).Count);
        Assert.Equal(2, PiqScreeningGrid.Filter(rows, string.Empty).Count);
        Assert.Equal(2, PiqScreeningGrid.Filter(rows, "   ").Count);
    }

    [Fact]
    public void TheFilterMatchesRecordedTextWithoutRegardToCase()
    {
        var rows = PiqScreeningGrid.From(Page(
            Opportunity("PIQX"),
            Opportunity("OTHER", company: "Other Holdings", sector: "Financials", industry: "Banks")));

        Assert.Equal("PIQX", Assert.Single(PiqScreeningGrid.Filter(rows, "piqx")).Symbol);
        Assert.Equal("PIQX", Assert.Single(PiqScreeningGrid.Filter(rows, "TECHNOLOGY")).Symbol);
        Assert.Equal("PIQX", Assert.Single(PiqScreeningGrid.Filter(rows, "software")).Symbol);
        Assert.Equal("PIQX", Assert.Single(PiqScreeningGrid.Filter(rows, "example")).Symbol);
    }

    [Fact]
    public void TwoFilterTokensMustBothMatchTheRecordedText()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("PIQX"), Opportunity("OTHER")));

        Assert.Single(PiqScreeningGrid.Filter(rows, "piqx technology"));

        // "PIQX" matches the first row and "banks" matches neither, so the conjunction is empty rather than the union.
        Assert.Empty(PiqScreeningGrid.Filter(rows, "piqx banks"));
    }

    [Fact]
    public void AFilterThatMatchesNothingReturnsNoRowRatherThanTheWholePage()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("PIQX")));

        Assert.Empty(PiqScreeningGrid.Filter(rows, "nothing-like-this-is-recorded"));
    }

    [Fact]
    public void RecordedOrderIsThePagesOrderUntouched()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("ZZZ"), Opportunity("AAA")));

        Assert.Equal(
            new[] { "ZZZ", "AAA" },
            PiqScreeningGrid.Sort(rows, PiqScreeningSort.RecordedOrder).Select(row => row.Symbol).ToArray());
    }

    [Fact]
    public void SortingBySymbolIsOrdinalAscending()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("ZZZ"), Opportunity("AAA"), Opportunity("MMM")));

        Assert.Equal(
            new[] { "AAA", "MMM", "ZZZ" },
            PiqScreeningGrid.Sort(rows, PiqScreeningSort.Symbol).Select(row => row.Symbol).ToArray());
    }

    [Fact]
    public void SortingByARecordedScoreOrdersTheRecordedValuesAndTieBreaksOnTheSymbol()
    {
        var rows = PiqScreeningGrid.From(Page(
            Opportunity("ZZZ", health: 50m),
            Opportunity("BBB", health: 90m),
            Opportunity("AAA", health: 50m)));

        Assert.Equal(
            new[] { "AAA", "ZZZ", "BBB" },
            PiqScreeningGrid.Sort(rows, PiqScreeningSort.ThesisHealth).Select(row => row.Symbol).ToArray());
    }

    [Fact]
    public void ASortNeverDropsOrDuplicatesARecordedRow()
    {
        var rows = PiqScreeningGrid.From(Page(Opportunity("AAA", health: 50m), Opportunity("AAA", health: 50m)));

        foreach (var sort in Enum.GetValues<PiqScreeningSort>())
        {
            Assert.Equal(rows.Count, PiqScreeningGrid.Sort(rows, sort).Count);
        }    }

    [Fact]
    public void TheGridAsksThePlatformForFiftyRowsByDefaultAndFiltersOnlyRecordedTextColumns()
    {
        Assert.Equal(50, PiqScreeningGrid.DefaultPageSize);
        Assert.Equal(new[] { "Symbol", "Company", "Sector", "Industry" }, PiqScreeningGrid.FilteredColumns.ToArray());
    }

    [Fact]
    public void AnAbsentMemorySearchProducesNoHit()
    {
        Assert.Empty(PiqMemorySearch.From(null));
        Assert.Empty(PiqMemorySearch.From(new PiqMemorySearchResponse("covered call", [], "Nothing matches.")));
    }

    [Fact]
    public void EveryServedHitBecomesOneProjectionInThePlatformsRankingOrder()
    {
        var response = new PiqMemorySearchResponse(
            "covered call",
            [
                Hit("Best match", snippet: "a <mark>covered call</mark> lesson", rank: 0.9f),
                Hit("Second match", snippet: "another <mark>call</mark>", rank: 0.4f),
            ],
            Note: null);

        var hits = PiqMemorySearch.From(response);

        Assert.Equal(2, hits.Count);
        Assert.Equal("Best match", hits[0].Title);
        Assert.Equal("Second match", hits[1].Title);
        Assert.Equal(0.9f, hits[0].Rank);
    }

    [Fact]
    public void TheHighlightDelimitersAreRemovedAndTheMatchedTextKept()
    {
        Assert.Equal("a covered call lesson", PiqMemorySearch.PlainSnippet("a <mark>covered call</mark> lesson"));
        Assert.Equal("a call", PiqMemorySearch.PlainSnippet("a <MARK>call</MARK>"));
    }

    [Fact]
    public void TheServedEntitiesAreDecodedOnce()
    {
        Assert.Equal("Q3 & Q4", PiqMemorySearch.PlainSnippet("Q3 &amp; Q4"));
        Assert.Equal("<guidance>", PiqMemorySearch.PlainSnippet("&lt;guidance&gt;"));
        Assert.Equal("she said \"cut\"", PiqMemorySearch.PlainSnippet("she said &quot;cut&quot;"));
        Assert.Equal("it's", PiqMemorySearch.PlainSnippet("it&#39;s"));
    }

    [Fact]
    public void AnEntityThatWasAlreadyEscapedIsNotDecodedTwiceIntoMarkup()
    {
        // "&amp;lt;" is the record's own literal "&lt;" — decoding it twice would turn it into an angle bracket and let a
        // record's text become markup (DEC-094).
        Assert.Equal("&lt;b&gt;", PiqMemorySearch.PlainSnippet("&amp;lt;b&amp;gt;"));
    }

    [Fact]
    public void ASnippetThatMentionsAScriptTagStaysText()
    {
        var snippet = PiqMemorySearch.PlainSnippet("the filing said <script>alert(1)</script> in a footnote");

        Assert.Equal("the filing said <script>alert(1)</script> in a footnote", snippet);
        Assert.DoesNotContain("<mark>", snippet, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnEmptySnippetProjectsToNothingRatherThanNullText()
    {
        Assert.Equal(string.Empty, PiqMemorySearch.PlainSnippet(null));
        Assert.Equal(string.Empty, PiqMemorySearch.PlainSnippet(string.Empty));
        Assert.Equal(string.Empty, PiqMemorySearch.PlainSnippet("   "));
    }

    [Fact]
    public void AHitCarriesTheServedSnippetAndTheSourceInWords()
    {
        var hit = Assert.Single(PiqMemorySearch.From(new PiqMemorySearchResponse(
            "q",
            [Hit("A lesson", snippet: "the <mark>lesson</mark> said so", source: MemorySourceKind.MemoryRecord)],
            Note: null)));

        Assert.Equal("the lesson said so", hit.Snippet);
        Assert.Equal("Memory record", hit.SourceLabel);
        Assert.Equal(MemorySourceKind.MemoryRecord, hit.Source);
    }

    [Fact]
    public void TheTwoSourcesAndTheThreeKindsAreLabelledInWords()
    {
        Assert.Equal("Memory record", PiqMemorySearch.SourceLabel(MemorySourceKind.MemoryRecord));
        Assert.Equal("Indexed document", PiqMemorySearch.SourceLabel(MemorySourceKind.IndexedDocument));

        Assert.Equal("Post-mortem", PiqMemorySearch.KindLabel(MemoryRecordKind.PostMortem));
        Assert.Equal("Lesson learned", PiqMemorySearch.KindLabel(MemoryRecordKind.Lesson));
        Assert.Equal("Outcome narrative", PiqMemorySearch.KindLabel(MemoryRecordKind.OutcomeNarrative));
    }

    [Fact]
    public void AnAnalogueThatBelongsToNoOpportunityKeepsThatAbsence()
    {
        var hit = Assert.Single(PiqMemorySearch.From(new PiqMemorySearchResponse(
            "q",
            [Hit("An old lesson", opportunityId: null)],
            Note: null)));

        Assert.Null(hit.OpportunityId);
    }

    private static OpportunitySummary Opportunity(
        string symbol,
        decimal health = 70m,
        decimal confidence = 70m,
        decimal predictability = 70m,
        int assumptions = 1,
        int risks = 1,
        int catalysts = 1,
        bool review = false,
        DateTime? assessedOn = null,
        string company = "PIQ Example Corp",
        string sector = "Technology",
        string industry = "Software") =>
        new(
            Guid.NewGuid(),
            symbol,
            company,
            "NASDAQ",
            sector,
            industry,
            true,
            new ThesisSummary(
                Guid.NewGuid(),
                "A recorded thesis.",
                confidence,
                predictability,
                health,
                ThesisLifecycleState.Monitored,
                review,
                assumptions,
                risks,
                catalysts,
                assessedOn));

    private static OpportunityPage Page(params OpportunitySummary[] items) =>
        new(items, items.Length, 0, PiqScreeningGrid.DefaultPageSize);

    private static PiqMemorySearchHit Hit(
        string title,
        string snippet = "a <mark>match</mark>",
        float rank = 0.5f,
        MemorySourceKind source = MemorySourceKind.MemoryRecord,
        Guid? opportunityId = null) =>
        new(
            Guid.NewGuid(),
            source,
            title,
            snippet,
            rank,
            opportunityId,
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc));
}
