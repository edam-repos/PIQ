using System.Text.RegularExpressions;
using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the two diagrams draw only what the platform recorded (<c>WI-0039</c>, <c>DEC-084</c> … <c>DEC-086</c>): the
/// grouping is the recorded validation status and nothing else, the colour is the one threshold table's answer for the
/// recorded confidence, an assumption nobody evaluated is unknown rather than red, and the event flow emits exactly the
/// two edge kinds a recorded column backs — never an event-to-expectation arrow, because no row records one.
/// </summary>
/// <remarks>
/// The Mermaid source is composed in C# precisely so these facts can exist: a browser cannot be asked whether an arrow
/// was fabricated, but the builder can be asked what it emitted (<c>DEC-088</c>).
/// </remarks>
public sealed class PiqDiagramPayloadTests
{
    private static readonly Guid TriggerEventId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void AThesisWithNoRecordedAssumptionDrawsNoDiagram()
    {
        Assert.Null(PiqThesisDiagram.From(null));
        Assert.Null(PiqThesisDiagram.From(Thesis()));
    }

    [Fact]
    public void OneGroupPerRecordedStatusInThePlatformVocabularyOrder()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Contradicted one", AssumptionValidationStatus.Contradicted, 20, evaluated: true),
            Assumption("Validated one", AssumptionValidationStatus.Validated, 82, evaluated: true),
            Assumption("Unverified one", AssumptionValidationStatus.Unverified, 0, evaluated: false),
            Assumption("Contradicted two", AssumptionValidationStatus.Contradicted, 10, evaluated: true)));

        Assert.NotNull(diagram);
        Assert.Equal(
            [AssumptionValidationStatus.Unverified, AssumptionValidationStatus.Validated, AssumptionValidationStatus.Contradicted],
            diagram!.Groups.Select(group => group.Status));

        // A group with no recorded row is absent, not drawn empty.
        Assert.DoesNotContain(diagram.Groups, group => group.Status == AssumptionValidationStatus.Challenged);
        Assert.Equal(2, diagram.Groups.Single(group => group.Status == AssumptionValidationStatus.Contradicted).Nodes.Count);
        Assert.Equal(4, diagram.NodeCount);
    }

    [Fact]
    public void EveryRecordedAssumptionBecomesExactlyOneNodeWithAUniqueKey()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true),
            Assumption("Margin expands", AssumptionValidationStatus.Challenged, 55, evaluated: true)));

        var nodes = diagram!.AllNodes.ToArray();

        Assert.Equal(2, nodes.Length);
        Assert.Equal(nodes.Length, nodes.Select(node => node.NodeKey).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(nodes, node => node.Statement == "Demand holds");
        Assert.Contains(nodes, node => node.Statement == "Margin expands");

        // The key is derived from the thesis, not from the clock: the same thesis produces the same keys.
        Assert.Equal(nodes.Select(node => node.NodeKey), PiqThesisDiagram.From(Thesis(
            Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true),
            Assumption("Margin expands", AssumptionValidationStatus.Challenged, 55, evaluated: true)))!.AllNodes.Select(node => node.NodeKey));
    }

    [Fact]
    public void TheGroupingIsTheOnlyEdgeTheAssumptionDiagramEmits()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true),
            Assumption("Margin expands", AssumptionValidationStatus.Challenged, 55, evaluated: true),
            Assumption("No debt wall", AssumptionValidationStatus.Validated, 90, evaluated: true)));

        var edges = Lines(diagram!.ToMermaidSource()).Where(line => line.Contains("-->", StringComparison.Ordinal)).ToArray();

        // One edge per group, from the thesis root to the group — never between two assumptions, because the platform
        // records no relationship between them (DEC-084).
        Assert.Equal(diagram.Groups.Count, edges.Length);

        foreach (var edge in edges)
        {
            Assert.StartsWith(PiqThesisDiagram.RootNodeKey + " -->", edge.TrimStart(), StringComparison.Ordinal);
            Assert.Matches(@"-->\|[^|]*\|\s+g\d+$", edge);
        }

        var nodeKeys = diagram.AllNodes.Select(node => node.NodeKey).ToArray();
        Assert.DoesNotContain(edges, edge => nodeKeys.Any(key => edge.Contains(" " + key + " ", StringComparison.Ordinal)));
    }

    [Fact]
    public void ANodeColourIsTheRecordedConfidenceThroughTheOneThresholdTable()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Healthy", AssumptionValidationStatus.Validated, 82, evaluated: true),
            Assumption("Watch", AssumptionValidationStatus.Challenged, 60, evaluated: true),
            Assumption("Critical", AssumptionValidationStatus.Contradicted, 20, evaluated: true),
            Assumption("Exactly at the floor", AssumptionValidationStatus.Validated, PiqScoreScale.HealthyFloor, evaluated: true),
            Assumption("Just under it", AssumptionValidationStatus.Validated, PiqScoreScale.HealthyFloor - 1, evaluated: true)));

        var byStatement = diagram!.AllNodes.ToDictionary(node => node.Statement, node => node.Tone);

        Assert.Equal(PiqScoreTone.Healthy, byStatement["Healthy"]);
        Assert.Equal(PiqScoreTone.Caution, byStatement["Watch"]);
        Assert.Equal(PiqScoreTone.Critical, byStatement["Critical"]);
        Assert.Equal(PiqScoreTone.Healthy, byStatement["Exactly at the floor"]);
        Assert.Equal(PiqScoreTone.Caution, byStatement["Just under it"]);

        // The class travels through PiqScoreScale, so "what colour is 74" still has one answer.
        Assert.All(diagram.AllNodes, node => Assert.Equal(PiqScoreScale.CssClass(node.Tone), node.CssClass));
    }

    [Fact]
    public void AnAssumptionNobodyEvaluatedIsUnknownRatherThanCritical()
    {
        // The column stores 0 because there is nothing else to store; rendering that as red would claim a measurement
        // the platform never made (DEC-044, DEC-085).
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Never assessed", AssumptionValidationStatus.Unverified, 0, evaluated: false)));

        var node = Assert.Single(diagram!.AllNodes);

        Assert.False(node.IsAssessed);
        Assert.Equal(PiqScoreTone.Unknown, node.Tone);
        Assert.Equal("piq-tone-unknown", node.CssClass);
        Assert.Contains("not evaluated", node.Label, StringComparison.Ordinal);
        Assert.DoesNotContain("confidence 0", node.Label, StringComparison.Ordinal);
        Assert.Equal(1, diagram.UnassessedCount);
    }

    [Fact]
    public void AStatementWithQuotesAnglesAndAmpersandsIsEscapedIntoTheGrammar()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("Management said \"no\" to <buybacks> & buybacks", AssumptionValidationStatus.Validated, 80, evaluated: true)));

        var source = diagram!.ToMermaidSource();

        Assert.Contains(PiqMermaidText.Quote, source, StringComparison.Ordinal);
        Assert.Contains(PiqMermaidText.LessThan, source, StringComparison.Ordinal);
        Assert.Contains(PiqMermaidText.GreaterThan, source, StringComparison.Ordinal);
        Assert.Contains("&amp; buybacks", source, StringComparison.Ordinal);

        // No raw quote survives inside a label: a stray one would end the quoted string and break the grammar.
        var nodeLines = Lines(source).Where(line => line.TrimStart().StartsWith("a0[", StringComparison.Ordinal)).ToArray();
        var nodeLine = Assert.Single(nodeLines);
        Assert.Equal(2, nodeLine.Count(character => character == '"'));
    }

    [Fact]
    public void AStatementWithANewlineStaysOneLineOfText()
    {
        var diagram = PiqThesisDiagram.From(Thesis(
            Assumption("First line\r\nsecond   line", AssumptionValidationStatus.Validated, 80, evaluated: true)));

        var nodeLine = Assert.Single(Lines(diagram!.ToMermaidSource()), line => line.TrimStart().StartsWith("a0[", StringComparison.Ordinal));

        Assert.Contains("First line second line", nodeLine, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryDiagramCarriesAnAccessibleTitleAndTheStatementAboutWhatTheEdgesMean()
    {
        var thesisDiagram = PiqThesisDiagram.From(Thesis(
            Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true)));

        var source = thesisDiagram!.ToMermaidSource();

        Assert.Contains("accTitle:", source, StringComparison.Ordinal);
        Assert.Contains("accDescr:", source, StringComparison.Ordinal);
        Assert.Contains("no parent/child link", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFourToneClassesAreDistinctIdentifierSafeNamesWithAColourEach()
    {
        var names = Enum.GetValues<PiqScoreTone>().Select(PiqMermaidText.ClassName).ToArray();

        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Assert.All(names, name => Assert.Matches("^[A-Za-z][A-Za-z0-9]*$", name));

        var classDefinitions = PiqMermaidText.ClassDefinitions().Split('\n');

        Assert.Equal(names.Length, classDefinitions.Length);
        foreach (var name in names)
        {
            Assert.Contains(classDefinitions, line => line.StartsWith("classDef " + name + " ", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ARecalibrationWithNoRecordedTriggerIsDrawnAloneAndCounted()
    {
        var flow = PiqEventFlowDiagram.From([Recalibration("Guidance cut", classification: "Negative")], Thesis());

        Assert.NotNull(flow);
        Assert.Single(flow!.Nodes);
        Assert.Empty(flow.Edges);
        Assert.Equal(1, flow.RecalibrationsWithoutTrigger);
        Assert.False(flow.HasRecordedEdges);
    }

    [Fact]
    public void TheFlowEmitsOnlyTheTwoRecordedEdgeKinds()
    {
        var assumption = Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true);
        var thesis = Thesis(assumption);

        var flow = PiqEventFlowDiagram.From(
            [Recalibration("Guidance cut", classification: "Negative", trigger: TriggerEventId, impacted: [assumption.AssumptionId])],
            thesis);

        Assert.NotNull(flow);
        Assert.Equal(2, flow!.Edges.Count);
        Assert.Contains(flow.Edges, edge => edge.Kind == PiqEventFlowEdgeKind.RecordedTrigger);
        Assert.Contains(flow.Edges, edge => edge.Kind == PiqEventFlowEdgeKind.ImplicatedAssumption);

        // The enum is the contract: two recorded columns, two arrow kinds. A third would need a third recorded column.
        Assert.Equal(2, Enum.GetValues<PiqEventFlowEdgeKind>().Length);

        var source = flow.ToMermaidSource();
        Assert.Contains("-->|\"triggered\"|", source, StringComparison.Ordinal);
        Assert.Contains("-->|\"implicated\"|", source, StringComparison.Ordinal);
        Assert.DoesNotContain("expectation", source.Replace(PiqMermaidText.EventFlowDescription, string.Empty, StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnImplicatedIdentifierThatNamesNoRecordedAssumptionIsCountedNotLabelled()
    {
        var flow = PiqEventFlowDiagram.From(
            [Recalibration("Guidance cut", classification: "Negative", trigger: TriggerEventId, impacted: [Guid.NewGuid()])],
            Thesis(Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true)));

        Assert.NotNull(flow);
        Assert.Equal(1, flow!.UnresolvedImpactCount);
        Assert.DoesNotContain(flow.Nodes, node => node.Kind == PiqEventFlowNodeKind.Assumption);
        Assert.Single(flow.Edges);
    }

    [Fact]
    public void TheFlowNamesTheSameAssumptionKeysAsTheAssumptionDiagram()
    {
        var assumption = Assumption("Demand holds", AssumptionValidationStatus.Validated, 80, evaluated: true);
        var thesis = Thesis(
            Assumption("Margin expands", AssumptionValidationStatus.Challenged, 55, evaluated: true),
            assumption);

        var thesisDiagram = PiqThesisDiagram.From(thesis)!;
        var expectedKey = thesisDiagram.AllNodes.Single(node => node.AssumptionKey == assumption.AssumptionId).NodeKey;

        var flow = PiqEventFlowDiagram.From(
            [Recalibration("Guidance cut", classification: "Negative", trigger: null, impacted: [assumption.AssumptionId])],
            thesis)!;

        var flowNode = Assert.Single(flow.Nodes, node => node.Kind == PiqEventFlowNodeKind.Assumption);

        Assert.Equal(expectedKey, flowNode.NodeKey);
    }

    [Fact]
    public void TheFlowIsBoundedToTheSixMostRecentRecalibrationsAndSaysSo()
    {
        // The route serves newest first, so "Event 0" is the most recent and "Event 7" the oldest.
        var newestFirst = Enumerable.Range(0, 8)
            .Select(index => Recalibration($"Event {index}", classification: "Neutral", trigger: null))
            .ToArray();

        var flow = PiqEventFlowDiagram.From(newestFirst, Thesis());

        Assert.NotNull(flow);
        Assert.Equal(PiqEventFlowDiagram.MaximumRecalibrations, flow!.RecalibrationsDrawn);
        Assert.True(flow.IsTruncated);

        // The six drawn are the newest six, laid out oldest first so the flow reads in the order it happened.
        Assert.Equal("Event 5", flow.Nodes.First().Label.Split(" · ")[0]);
        Assert.Equal("Event 0", flow.Nodes.Last().Label.Split(" · ")[0]);
        Assert.DoesNotContain(flow.Nodes, node => node.Label.Contains("Event 6", StringComparison.Ordinal));
        Assert.DoesNotContain(flow.Nodes, node => node.Label.Contains("Event 7", StringComparison.Ordinal));
    }

    [Fact]
    public void AFlowWithNothingRecordedDrawsNothing()
    {
        Assert.Null(PiqEventFlowDiagram.From(null, Thesis()));
        Assert.Null(PiqEventFlowDiagram.From([], Thesis()));
    }

    [Fact]
    public void AnAssumptionNodeInTheFlowCarriesTheSameColourAsInTheGraph()
    {
        var assumption = Assumption("Demand holds", AssumptionValidationStatus.Validated, 82, evaluated: true);

        var flow = PiqEventFlowDiagram.From(
            [Recalibration("Guidance cut", classification: "Positive", trigger: null, impacted: [assumption.AssumptionId])],
            Thesis(assumption))!;

        var node = Assert.Single(flow.Nodes, node => node.Kind == PiqEventFlowNodeKind.Assumption);

        Assert.Equal(PiqScoreTone.Healthy, node.Tone);
        Assert.Contains("class " + node.NodeKey + " " + PiqMermaidText.ClassName(PiqScoreTone.Healthy), flow.ToMermaidSource(), StringComparison.Ordinal);
    }

    private static string[] Lines(string source) =>
        source.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    private static RecordedAssumption Assumption(string statement, string status, decimal confidence, bool evaluated) =>
        new(Guid.NewGuid(), statement, status, confidence, evaluated ? new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc) : null);

    private static RecordedThesis Thesis(params RecordedAssumption[] assumptions) => new(
        ThesisId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
        OpportunityId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
        ThesisStatement: "A living thesis recorded for the diagram facts.",
        ConfidenceScore: 61,
        PredictabilityScore: 54,
        ThesisHealthScore: 68,
        LifecycleState: ThesisLifecycleState.Monitored,
        AvailableTransitions: [],
        RequiresHumanReview: false,
        LastHealthAssessmentAt: null,
        Assumptions: assumptions,
        Risks: [],
        Catalysts: [],
        LatestAssessment: null,
        Transitions: []);

    private static RecordedRecalibration Recalibration(
        string title,
        string classification,
        Guid? trigger = null,
        IReadOnlyList<Guid>? impacted = null) => new(
        RecalibrationId: Guid.NewGuid(),
        OpportunityId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
        TriggerEventId: trigger,
        EventType: "CorporateEvent",
        EventTitle: title,
        Classification: classification,
        Magnitude: 62.5m,
        RequiresNotification: true,
        OpportunityAdjustment: -4m,
        RiskAdjustment: 3m,
        ConfidenceAdjustment: -2m,
        ImpactedAssumptionIds: impacted ?? [],
        AssessmentId: null,
        Rationale: "Recorded rationale.",
        OccurredAt: new DateTime(2026, 11, 24, 14, 30, 0, DateTimeKind.Utc));
}
