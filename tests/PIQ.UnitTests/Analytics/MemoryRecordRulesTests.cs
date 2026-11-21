using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins the Digital Investment Memory rules of WI-0033: a record needs a title, a narrative and something to be attached to,
/// it is normalised before it is stored, and it may not claim to be about a moment that has not happened yet.
/// </summary>
public sealed class MemoryRecordRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    private static readonly Guid Opportunity = Guid.Parse("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void ARecordWithoutATitleIsRefusedBecauseNobodyCouldFindIt()
    {
        var validation = Validate(Draft() with { Title = "   " });

        Assert.False(validation.IsValid);
        Assert.Contains("needs a title", validation.Reason, StringComparison.Ordinal);
        Assert.Null(validation.Record);
    }

    [Fact]
    public void ATitleLongerThanTheBoundIsRefused()
    {
        var validation = Validate(Draft() with { Title = new string('x', MemoryRecordRules.TitleMaximumLength + 1) });

        Assert.False(validation.IsValid);
        Assert.Contains("at most 200 characters", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordWithoutANarrativeIsRefusedBecauseItSaysNothing()
    {
        var validation = Validate(Draft() with { Narrative = "" });

        Assert.False(validation.IsValid);
        Assert.Contains("needs a narrative", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordAttachedToNeitherAnOpportunityNorASymbolIsRefused()
    {
        var validation = Validate(Draft() with { OpportunityId = null, Symbol = " " });

        Assert.False(validation.IsValid);
        Assert.Contains("must name an opportunity or a symbol", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ARecordDatedAfterItWasRecordedIsAForecastAndIsRefused()
    {
        var validation = Validate(Draft() with { OccurredAt = Now.AddDays(1).UtcDateTime });

        Assert.False(validation.IsValid);
        Assert.Contains("cannot be dated after the instant it is recorded", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TooManyCitedFingerprintsAreRefused()
    {
        var citations = Enumerable.Range(0, MemoryRecordRules.EvidenceMaximumCount + 1)
            .Select(index => $"fingerprint-{index}")
            .ToArray();

        var validation = Validate(Draft() with { EvidenceFingerprints = citations });

        Assert.False(validation.IsValid);
        Assert.Contains("at most 20 evidence fingerprints", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AKindOutsideTheVocabularyIsRefused()
    {
        var validation = Validate(Draft() with { Kind = (MemoryRecordKind)42 });

        Assert.False(validation.IsValid);
        Assert.Contains("is not a kind of memory record", validation.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ASubmittedRecordIsNormalisedBeforeItIsStored()
    {
        var validation = Validate(
            Draft() with
            {
                Symbol = " msft ",
                Title = "  The margin call nobody sized for  ",
                Narrative = "  The position was sized against the thesis, not against the drawdown.  ",
                EvidenceFingerprints = ["fp-a", " fp-a ", "", "fp-b"],
                OccurredAt = Now.AddDays(-30).UtcDateTime,
                OpportunityId = Opportunity,
            },
            author: "  analyst  ");

        Assert.True(validation.IsValid);

        var record = Assert.IsType<MemoryRecord>(validation.Record);

        Assert.Equal("MSFT", record.Symbol);
        Assert.Equal("The margin call nobody sized for", record.Title);
        Assert.Equal("The position was sized against the thesis, not against the drawdown.", record.Narrative);
        Assert.Equal(
            ["fp-a", "fp-b"],
            System.Text.Json.JsonSerializer.Deserialize<string[]>(record.EvidenceFingerprintsJson) ?? []);
        Assert.Equal("analyst", record.Author);
        Assert.Equal(MemoryRecordKind.Lesson, record.Kind);
        Assert.Equal(Now.UtcDateTime, record.RecordedAt);
        Assert.Equal(Now.AddDays(-30).UtcDateTime, record.OccurredAt);
        Assert.NotEqual(Guid.Empty, record.MemoryRecordId);
    }

    [Fact]
    public void ARecordWithNoAuthorIsRecordedAsUnattributedRatherThanAnonymous()
    {
        var validation = Validate(Draft(), author: "   ");

        Assert.True(validation.IsValid);
        Assert.Equal("unattributed", validation.Record!.Author);
    }

    [Fact]
    public void AnOmittedOccurrenceDefaultsToTheInstantOfRecording()
    {
        var validation = Validate(Draft() with { OccurredAt = null });

        Assert.True(validation.IsValid);
        Assert.Equal(Now.UtcDateTime, validation.Record!.OccurredAt);
    }

    private static MemoryRecordDraft Draft() => new(
        MemoryRecordKind.Lesson,
        Opportunity,
        "MSFT",
        "A lesson about sizing",
        "The position was sized against the thesis rather than against the drawdown.");

    private static MemoryRecordValidation Validate(MemoryRecordDraft draft, string author = "analyst") =>
        MemoryRecordRules.Validate(draft, author, Now.UtcDateTime);
}
