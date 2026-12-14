using PIQ.Domain.Analytics;
using PIQ.Domain.Connectors;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Pins <c>WAVE-5.2</c> (<c>WI-0299</c>): an ingestion's outcome accounts for both stores — a projection that wrote every document
/// is a success, one that wrote fewer is a partial success with the counts named, and a failure names its reason.
/// </summary>
public sealed class IngestionProjectionRuleTests
{
    [Fact]
    public void AProjectionThatWroteEveryDocumentIsASuccess()
    {
        var outcome = IngestionProjectionRule.Evaluate(requested: 3, written: 3);

        Assert.Equal(IngestionOutcome.Succeeded, outcome.Outcome);
        Assert.Null(outcome.Detail);
    }

    [Fact]
    public void AShortProjectionNamesBothCounts()
    {
        var outcome = IngestionProjectionRule.Evaluate(requested: 3, written: 2);

        Assert.Equal(IngestionOutcome.PartiallySucceeded, outcome.Outcome);
        Assert.NotNull(outcome.Detail);
        Assert.Contains("wrote 2 of 3 document(s)", outcome.Detail!, StringComparison.Ordinal);
        Assert.Contains("two stores disagree", outcome.Detail!, StringComparison.Ordinal);
    }

    [Fact]
    public void AProjectionThatFailedNamesItsReasonAndKeepsTheRows()
    {
        var outcome = IngestionProjectionRule.Evaluate(requested: 3, written: 0, failure: "the search store refused the connection");

        Assert.Equal(IngestionOutcome.PartiallySucceeded, outcome.Outcome);
        Assert.Contains("wrote 0 of 3 document(s)", outcome.Detail!, StringComparison.Ordinal);
        Assert.Contains("the search store refused the connection", outcome.Detail!, StringComparison.Ordinal);
        Assert.Contains("canonical rows stand", outcome.Detail!, StringComparison.Ordinal);
    }

    [Fact]
    public void AnIngestionWithNoDocumentsIsNotAPartialSuccess()
    {
        var outcome = IngestionProjectionRule.Evaluate(requested: 0, written: 0);

        Assert.Equal(IngestionOutcome.Succeeded, outcome.Outcome);
        Assert.Null(outcome.Detail);
    }
}
