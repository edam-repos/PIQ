using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the reaction arithmetic (<c>WAVE-3.50</c>, <c>WI-0232</c>): the first session after the event, the change into it, and its
/// volume against the sessions before it — or <c>null</c> when the recorded series cannot answer.
/// </summary>
public sealed class PiqEventReactionTests
{
    private static readonly DateTime Event = new(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheFirstSessionAfterTheEventIsTheReaction()
    {
        var reaction = PiqEventReactions.TryCompute(Event, Bars(priorClose: 100m, sessionClose: 102m));

        Assert.NotNull(reaction);
        Assert.Equal(new DateOnly(2026, 11, 6), reaction!.SessionDate);
        Assert.Equal(2.00m, reaction.ReturnPercent);
        Assert.Equal(2.00m, reaction.VolumeRatio);

        // The baseline is every recorded session before the reaction session, up to twenty.
        Assert.Equal(4, reaction.BaselineSessions);
    }

    [Fact]
    public void ADownSessionIsReportedWithItsSign()
    {
        var reaction = PiqEventReactions.TryCompute(Event, Bars(priorClose: 100m, sessionClose: 98.5m));

        Assert.NotNull(reaction);
        Assert.Equal(-1.50m, reaction!.ReturnPercent);
        Assert.StartsWith("Next session: -1.5%", reaction.Describe(), StringComparison.Ordinal);
    }

    [Fact]
    public void AQuietSessionContrastsWithAHeavyOne()
    {
        var quiet = PiqEventReactions.TryCompute(Event, Bars(priorClose: 100m, sessionClose: 100m, sessionVolume: 100));
        var heavy = PiqEventReactions.TryCompute(Event, Bars(priorClose: 100m, sessionClose: 100m, sessionVolume: 400));

        Assert.Equal(0.10m, quiet!.VolumeRatio);
        Assert.Equal(0.40m, heavy!.VolumeRatio);
    }

    [Fact]
    public void NoSessionAfterTheEventMeansNoReaction()
    {
        var bars = new[]
        {
            Bar(new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc), 100m, 1000),
            Bar(new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc), 101m, 1000),
        };

        Assert.Null(PiqEventReactions.TryCompute(Event, bars));
        Assert.Null(PiqEventReactions.TryCompute(Event, null));
    }

    [Fact]
    public void TheTimelineShowsTheReactionOnAFilingEntry()
    {
        var recorded = new RecordedEventMetadata(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "CorporateEvent",
            Event,
            "sec-edgar",
            System.Text.Json.JsonDocument.Parse(
                """{ "title": "8-K filed 2026-11-05", "summary": "SEC EDGAR filing 8-K (8-K) received 2026-11-05; accession 0001193125-26-448357; primary document d177209d8k.htm.", "eventType": "Filing" }""")
                .RootElement.Clone(),
            PayloadParsed: true,
            CreatedAt: Event);

        var entry = Assert.Single(PiqTimeline.Build([recorded], null, null, 40, Bars(priorClose: 100m, sessionClose: 102m)));

        Assert.Equal("8-K — Current report (material event)", entry.Title);
        Assert.StartsWith("Next session: +2%", entry.Impact, StringComparison.Ordinal);
        Assert.Contains("volume 2× the 4-session average", entry.Impact, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoCapturesOfOneFilingCollapseToTheRicherOne()
    {
        var older = new RecordedEventMetadata(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "CorporateEvent",
            Event,
            "sec-edgar",
            System.Text.Json.JsonDocument.Parse(
                """{ "title": "8-K filed 2026-11-05", "summary": "SEC EDGAR filing 8-K (8-K) received 2026-11-05; accession 0001193125-26-448357; primary document d177209d8k.htm.", "eventType": "Filing" }""")
                .RootElement.Clone(),
            PayloadParsed: true,
            CreatedAt: Event);

        var richer = new RecordedEventMetadata(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "CorporateEvent",
            Event,
            "sec-edgar",
            System.Text.Json.JsonDocument.Parse(
                """{ "title": "8-K — Current report (material event)", "summary": "Microsoft Corporation filed a current report (8-K) on 5 Nov 2026.", "eventType": "Filing", "form": "8-K", "formLabel": "Current report (material event)", "items": "2.02, 9.01", "company": "Microsoft Corporation", "accession": "0001193125-26-448357", "primaryDocument": "d177209d8k.htm", "filingUrl": "https://www.sec.gov/Archives/edgar/data/789019/000119312526448357/d177209d8k.htm" }""")
                .RootElement.Clone(),
            PayloadParsed: true,
            CreatedAt: Event);

        var entry = Assert.Single(PiqTimeline.Build([older, richer], null, null));

        Assert.Contains("2.02 Results of operations and financial condition", entry.Chips!);
        Assert.Equal("https://www.sec.gov/Archives/edgar/data/789019/000119312526448357/d177209d8k.htm", entry.Link);
    }

    private static RecordedBar[] Bars(decimal priorClose, decimal sessionClose, long sessionVolume = 2000)
    {
        var bars = new List<RecordedBar>();

        for (var day = 1; day <= 3; day++)
        {
            bars.Add(Bar(new DateTime(2026, 11, day, 0, 0, 0, DateTimeKind.Utc), 100m + day, 1000));
        }

        bars.Add(Bar(Event, priorClose, 1000));
        bars.Add(Bar(new DateTime(2026, 11, 6, 0, 0, 0, DateTimeKind.Utc), sessionClose, sessionVolume));

        return [.. bars];
    }

    private static RecordedBar Bar(DateTime date, decimal close, long volume) =>
        new(date, close, close, close, close, volume);
}
