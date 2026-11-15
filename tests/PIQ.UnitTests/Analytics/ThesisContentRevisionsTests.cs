using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Analytics;

/// <summary>
/// Proves the digest behind a recorded thesis content revision (WI-0078): a revision is a change, the first
/// submission is <c>created</c>, a resubmission that reproduces the recorded body is <c>unchanged</c> and must not
/// be stored, and a reordered list is not a change.
/// </summary>
public sealed class ThesisContentRevisionsTests
{
    private static readonly DateTime ExpectedDate = new(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TheFirstRevision_IsRecordedAsCreated()
    {
        var snapshot = ThesisContentRevisions.Snapshot(Thesis(statement: "Data-centre demand compounds."));

        Assert.Equal(ThesisContentRevisions.CreatedSummary, ThesisContentRevisions.Summarize(null, snapshot));
    }

    [Fact]
    public void AnIdenticalBody_IsUnchanged_SoNoRevisionIsWritten()
    {
        var first = ThesisContentRevisions.Snapshot(Thesis(statement: "Data-centre demand compounds."));
        var second = ThesisContentRevisions.Snapshot(Thesis(statement: "Data-centre demand compounds."));

        var summary = ThesisContentRevisions.Summarize(Revision(first), second);

        Assert.Equal(ThesisContentRevisions.UnchangedSummary, summary);
        Assert.True(ThesisContentRevisions.IsUnchanged(summary));
    }

    [Fact]
    public void OnlyTheSectionsThatMoved_AreNamed()
    {
        var previous = ThesisContentRevisions.Snapshot(Thesis(statement: "Data-centre demand compounds.", riskName: "Export controls"));

        var current = ThesisContentRevisions.Snapshot(
            Thesis(statement: "Data-centre demand compounds for three years.", riskName: "Export controls"));

        Assert.Equal(ThesisContentRevisions.StatementSection, ThesisContentRevisions.Summarize(Revision(previous), current));
    }

    [Fact]
    public void SeveralMovedSections_AreListedInFixedOrder()
    {
        var previous = ThesisContentRevisions.Snapshot(Thesis(statement: "Old statement."));
        var current = ThesisContentRevisions.Snapshot(
            Thesis(statement: "New statement.", riskName: "Export controls", includeCatalyst: false));

        var summary = ThesisContentRevisions.Summarize(Revision(previous), current);

        // Order is the document's order, not the order of the comparison: statement, assumptions, risks, catalysts.
        Assert.Equal(
            $"{ThesisContentRevisions.StatementSection}, {ThesisContentRevisions.RisksSection}, {ThesisContentRevisions.CatalystsSection}",
            summary);
    }

    [Fact]
    public void ReorderingAnAssumptionList_IsNotAChange()
    {
        var forward = ThesisContentRevisions.Snapshot(
            Thesis(assumptions: ["Demand grows.", "Margins expand."]));
        var reversed = ThesisContentRevisions.Snapshot(
            Thesis(assumptions: ["Margins expand.", "Demand grows."]));

        Assert.Equal(forward.AssumptionsFingerprint, reversed.AssumptionsFingerprint);
        Assert.True(ThesisContentRevisions.IsUnchanged(ThesisContentRevisions.Summarize(Revision(forward), reversed)));
    }

    [Fact]
    public void TheDigestChanges_WhenAnAssumptionsEvidenceMoves()
    {
        var validated = ThesisContentRevisions.Snapshot(Thesis(status: "Validated", confidence: 90m));
        var contradicted = ThesisContentRevisions.Snapshot(Thesis(status: "Contradicted", confidence: 90m));

        Assert.NotEqual(validated.AssumptionsFingerprint, contradicted.AssumptionsFingerprint);
    }

    [Fact]
    public void TheSnapshot_CountsTheRecordedBody()
    {
        var snapshot = ThesisContentRevisions.Snapshot(
            Thesis(assumptions: ["Demand grows.", "Margins expand."], riskName: "Export controls"));

        Assert.Equal(2, snapshot.AssumptionCount);
        Assert.Equal(1, snapshot.RiskCount);
        Assert.Equal(1, snapshot.CatalystCount);
        Assert.Equal(64, snapshot.StatementFingerprint.Length);
    }

    private static ThesisContentRevision Revision(ThesisContentSnapshot snapshot) =>
        new()
        {
            RevisionId = Guid.NewGuid(),
            StatementFingerprint = snapshot.StatementFingerprint,
            AssumptionsFingerprint = snapshot.AssumptionsFingerprint,
            RisksFingerprint = snapshot.RisksFingerprint,
            CatalystsFingerprint = snapshot.CatalystsFingerprint,
        };

    private static InvestmentThesis Thesis(
        string statement = "Demand compounds.",
        string? riskName = null,
        bool includeCatalyst = true,
        IReadOnlyList<string>? assumptions = null,
        string status = "Validated",
        decimal confidence = 80m)
    {
        var thesis = new InvestmentThesis
        {
            ThesisId = Guid.NewGuid(),
            ThesisStatement = statement,
        };

        foreach (var assumptionStatement in assumptions ?? ["Demand grows."])
        {
            thesis.Assumptions.Add(new Assumption
            {
                AssumptionId = Guid.NewGuid(),
                Statement = assumptionStatement,
                ValidationStatus = status,
                ConfidenceScore = confidence,
                LastEvaluatedDate = ExpectedDate,
            });
        }

        if (riskName is not null)
        {
            thesis.Risks.Add(new RiskFactor
            {
                Name = riskName,
                Description = "Tightening export rules would cap the addressable market.",
                Severity = "High",
                ProbabilityPercent = 40m,
                Mitigation = "Track the published control list each quarter.",
            });
        }

        if (includeCatalyst)
        {
            thesis.Catalysts.Add(new Catalyst
            {
                Name = "Accelerated compute launch",
                Description = "The next platform cycle ships.",
                ExpectedDate = ExpectedDate,
                PotentialImpact = "High",
            });
        }

        return thesis;
    }
}
