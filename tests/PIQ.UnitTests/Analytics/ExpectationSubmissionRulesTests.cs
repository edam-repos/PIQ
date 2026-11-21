using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins the rules an expectation submission has to satisfy (WI-0081): the category is normalised and bounded, a
/// submission that repeats an <em>unresolved</em> row is a repeat rather than a second opinion, and a recorded row
/// starts open with no outcome.
/// </summary>
public sealed class ExpectationSubmissionRulesTests
{
    [Fact]
    public void TheType_IsTrimmedSoTwoSpellingsCannotBecomeTwoMeasures()
    {
        Assert.Equal("Revenue", ExpectationSubmissionRules.NormalizeType("  Revenue  "));
        Assert.Equal(string.Empty, ExpectationSubmissionRules.NormalizeType(null));
        Assert.Equal(string.Empty, ExpectationSubmissionRules.NormalizeType("   "));
    }

    [Fact]
    public void ABlankType_IsRefusedWithAReason()
    {
        var reason = ExpectationSubmissionRules.ValidateType(string.Empty);

        Assert.NotNull(reason);
        Assert.Contains("must name the measure", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void ATypeAtTheColumnBoundary_IsAcceptedAndOneCharacterMoreIsNot()
    {
        Assert.Null(ExpectationSubmissionRules.ValidateType(new string('a', ExpectationSubmissionRules.MaximumTypeLength)));

        var reason = ExpectationSubmissionRules.ValidateType(
            new string('a', ExpectationSubmissionRules.MaximumTypeLength + 1));

        Assert.NotNull(reason);
        Assert.Contains("64", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnresolvedRowWithTheSameValue_IsTheRepeat()
    {
        var recorded = new[]
        {
            Row("Revenue", 110m, actual: 0m, status: "Open"),
            Row("PriceTarget", 240m, actual: 0m, status: "Open"),
        };

        var repeated = ExpectationSubmissionRules.FindRepeatedUnresolved(recorded, "revenue", 110m);

        Assert.NotNull(repeated);
        Assert.Equal("Revenue", repeated!.ExpectationType);
    }

    [Fact]
    public void ADifferentValue_IsANewExpectationEvenForTheSameMeasure()
    {
        var recorded = new[] { Row("Revenue", 110m, actual: 0m, status: "Open") };

        Assert.Null(ExpectationSubmissionRules.FindRepeatedUnresolved(recorded, "Revenue", 115m));
    }

    [Fact]
    public void AResolvedRow_IsAClosedCycleSoTheSameExpectationIsRecordedAgain()
    {
        // The outcome is recorded, so the next identical expectation is a new cycle rather than a duplicate: a
        // quarter that missed and is expected to miss again must be recordable twice.
        var recorded = new[] { Row("Revenue", 110m, actual: 104m, status: "Missed") };

        Assert.Null(ExpectationSubmissionRules.FindRepeatedUnresolved(recorded, "Revenue", 110m));
    }

    [Fact]
    public void ARowMarkedResolvedByItsStatusAlone_IsAlsoAClosedCycle()
    {
        // The predicate is shared with the governance calculator, which counts a non-zero actual *or* a status other
        // than pending/open as resolved.
        var recorded = new[] { Row("Revenue", 110m, actual: 0m, status: "Realized") };

        Assert.Null(ExpectationSubmissionRules.FindRepeatedUnresolved(recorded, "Revenue", 110m));
    }

    [Fact]
    public void ACreatedRecord_StartsOpenWithNoOutcome()
    {
        var recordedAt = new DateTime(2026, 3, 16, 14, 30, 0, DateTimeKind.Utc);

        var record = ExpectationSubmissionRules.CreateRecord("Revenue", 110m, recordedAt);

        Assert.Equal(recordedAt, record.CreatedDate);
        Assert.Equal("Revenue", record.ExpectationType);
        Assert.Equal(110m, record.ExpectedValue);
        Assert.Equal(0m, record.ActualValue);
        Assert.Equal(0m, record.Variance);
        Assert.Equal(ExpectationSubmissionRules.OpenStatus, record.Status);
        Assert.False(ExpectationGovernanceCalculator.IsResolved(record));
    }

    [Fact]
    public void AnOutcomeAboveTheExpectation_IsExceededAndCarriesAPositiveVariance()
    {
        var record = ExpectationSubmissionRules.CreateRecord("Revenue", 110m, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc));

        ExpectationSubmissionRules.ApplyOutcome(record, 118m);

        Assert.Equal(118m, record.ActualValue);
        Assert.Equal(8m, record.Variance);
        Assert.Equal(ExpectationSubmissionRules.ExceededStatus, record.Status);
        Assert.True(ExpectationGovernanceCalculator.IsResolved(record));
    }

    [Fact]
    public void AnOutcomeBelowTheExpectation_IsMissedAndCarriesANegativeVariance()
    {
        var record = ExpectationSubmissionRules.CreateRecord("Revenue", 110m, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc));

        ExpectationSubmissionRules.ApplyOutcome(record, 104m);

        Assert.Equal(-6m, record.Variance);
        Assert.Equal(ExpectationSubmissionRules.MissedStatus, record.Status);
    }

    [Fact]
    public void AnOutcomeOnTheNumber_IsRealized()
    {
        var record = ExpectationSubmissionRules.CreateRecord("Revenue", 110m, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc));

        ExpectationSubmissionRules.ApplyOutcome(record, 110m);

        Assert.Equal(0m, record.Variance);
        Assert.Equal(ExpectationSubmissionRules.RealizedStatus, record.Status);
    }

    [Fact]
    public void AZeroOutcome_IsAResolvedExpectationBecauseItsStatusSaysSo()
    {
        // Zero is a legitimate realised value (revenue of nothing); the resolved predicate cannot rest on the value
        // alone, which is why the status carries the answer.
        var record = ExpectationSubmissionRules.CreateRecord("Dividend", 2m, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc));

        ExpectationSubmissionRules.ApplyOutcome(record, 0m);

        Assert.Equal(ExpectationSubmissionRules.MissedStatus, record.Status);
        Assert.True(ExpectationGovernanceCalculator.IsResolved(record));
    }
    private static ExpectationRecord Row(string type, decimal expected, decimal actual, string status) =>
        new()
        {
            CreatedDate = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            ExpectationType = type,
            ExpectedValue = expected,
            ActualValue = actual,
            Variance = actual - expected,
            Status = status,
        };
}
