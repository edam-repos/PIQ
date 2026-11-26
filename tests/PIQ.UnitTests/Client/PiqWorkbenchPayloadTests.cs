using PIQ.Client.Shared;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves what Workbench 1 and Workbench 3 may draw (<c>WI-0040</c>, <c>WI-0044</c>, <c>DEC-090</c>, <c>DEC-092</c>): one
/// recorded assumption becomes one meter coloured by the one threshold table, an assumption nobody evaluated is an absence
/// rather than a low score, the scenario panel carries only bands the platform recorded, and the risk inventory counts the
/// three recorded domains without scoring anything.
/// </summary>
public sealed class PiqWorkbenchPayloadTests
{
    private static readonly Guid OpportunityId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

    [Fact]
    public void AThesisThatWasNotReadProducesAnEmptyBoardRatherThanAnEmptyMeter()
    {
        var board = PiqAssumptionBoard.From(null);

        Assert.True(board.IsEmpty);
        Assert.Empty(board.Meters);
        Assert.Empty(board.Groups);
        Assert.Equal(0, board.UnassessedCount);
    }

    [Fact]
    public void AThesisWithNoRecordedAssumptionProducesAnEmptyBoard()
    {
        var board = PiqAssumptionBoard.From(Thesis());

        Assert.True(board.IsEmpty);
        Assert.Empty(board.Groups);
    }

    [Fact]
    public void EveryRecordedAssumptionBecomesExactlyOneMeterInTheOrderTheRouteServedThem()
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("First statement", AssumptionValidationStatus.Validated, 82m, new DateTime(2026, 11, 2)),
            Assumption("Second statement", AssumptionValidationStatus.Challenged, 60m, new DateTime(2026, 11, 3))));

        Assert.Equal(2, board.Meters.Count);
        Assert.Equal("First statement", board.Meters[0].Statement);
        Assert.Equal("Second statement", board.Meters[1].Statement);
        Assert.Equal(82m, board.Meters[0].Confidence);
        Assert.Equal(AssumptionValidationStatus.Challenged, board.Meters[1].Status);
    }

    [Theory]
    [InlineData(82, PiqScoreTone.Healthy)]
    [InlineData(75, PiqScoreTone.Healthy)]
    [InlineData(74, PiqScoreTone.Caution)]
    [InlineData(60, PiqScoreTone.Caution)]
    [InlineData(50, PiqScoreTone.Caution)]
    [InlineData(49, PiqScoreTone.Critical)]
    [InlineData(20, PiqScoreTone.Critical)]
    public void AMetersToneIsTheRecordedConfidenceThroughTheOneThresholdTable(int confidence, PiqScoreTone expected)
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("A statement", AssumptionValidationStatus.Validated, confidence, new DateTime(2026, 11, 2))));

        Assert.Equal(expected, Assert.Single(board.Meters).Tone);
    }

    [Fact]
    public void AnAssumptionNobodyEvaluatedIsUnknownRatherThanCriticalEvenAtAHighStoredConfidence()
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("Never evaluated", AssumptionValidationStatus.Unverified, 95m, evaluatedOn: null)));

        var meter = Assert.Single(board.Meters);

        Assert.False(meter.IsAssessed);
        Assert.Equal(PiqScoreTone.Unknown, meter.Tone);
        Assert.Null(meter.LastEvaluatedDate);
        Assert.Equal(1, board.UnassessedCount);

        // The stored value still travels — it is a recorded column — but the meter is not presented as a measurement.
        Assert.Equal(95m, meter.Confidence);
    }

    [Fact]
    public void TheRecordedStatusGroupsFollowThePlatformVocabularyOrderNotTheRowOrder()
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("Contradicted first", AssumptionValidationStatus.Contradicted, 20m, new DateTime(2026, 11, 2)),
            Assumption("Validated second", AssumptionValidationStatus.Validated, 80m, new DateTime(2026, 11, 2)),
            Assumption("Challenged third", AssumptionValidationStatus.Challenged, 55m, new DateTime(2026, 11, 2))));

        Assert.Equal(
            new[] { AssumptionValidationStatus.Unverified, AssumptionValidationStatus.Validated, AssumptionValidationStatus.Challenged, AssumptionValidationStatus.Contradicted },
            AssumptionValidationStatus.All.ToArray());

        // Unverified recorded nothing, so it is absent rather than drawn with a zero count.
        Assert.Equal(
            new[] { AssumptionValidationStatus.Validated, AssumptionValidationStatus.Challenged, AssumptionValidationStatus.Contradicted },
            board.Groups.Select(group => group.Status).ToArray());
    }

    [Fact]
    public void ARecordedStatusThePlatformDoesNotNameKeepsItsTextAndSortsAfterTheKnownOnes()
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("Unknown status", "Withdrawn", 40m, new DateTime(2026, 11, 2)),
            Assumption("Known status", AssumptionValidationStatus.Validated, 80m, new DateTime(2026, 11, 2))));

        Assert.Equal(2, board.Groups.Count);
        Assert.Equal(AssumptionValidationStatus.Validated, board.Groups[0].Status);
        Assert.Equal("Withdrawn", board.Groups[1].Status);
        Assert.Equal(1, board.Groups[1].Count);
    }

    [Fact]
    public void TheGroupCountsAreTalliesOfTheRecordedRowsAndSumToTheMeterCount()
    {
        var board = PiqAssumptionBoard.From(Thesis(
            Assumption("One", AssumptionValidationStatus.Validated, 80m, new DateTime(2026, 11, 2)),
            Assumption("Two", AssumptionValidationStatus.Validated, 81m, new DateTime(2026, 11, 2)),
            Assumption("Three", AssumptionValidationStatus.Challenged, 55m, new DateTime(2026, 11, 2)),
            Assumption("Four", AssumptionValidationStatus.Unverified, 0m, evaluatedOn: null)));

        Assert.Equal(4, board.Meters.Count);
        Assert.Equal(4, board.Groups.Sum(group => group.Count));
        Assert.Equal(2, board.Groups.Single(group => group.Status == AssumptionValidationStatus.Validated).Count);
        Assert.Equal(1, board.UnassessedCount);
    }

    [Fact]
    public void ARecordedAssessmentThatWasNotAssessableProducesNoScenario()
    {
        var assessment = Assessment(assessable: false, bear: null, baseValue: null, bull: null);

        Assert.Null(PiqExpectationPanel.From(assessment));
    }

    [Fact]
    public void AnAssessableRecordWithAMissingBandProducesNoScenarioRatherThanABandOfZero()
    {
        Assert.Null(PiqExpectationPanel.From(Assessment(assessable: true, bear: 1m, baseValue: 2m, bull: null)));
        Assert.Null(PiqExpectationPanel.From(Assessment(assessable: true, bear: 1m, baseValue: null, bull: 3m)));
    }

    [Fact]
    public void NoRecordedAssessmentProducesNoScenario()
    {
        Assert.Null(PiqExpectationPanel.From(null));
    }

    [Fact]
    public void TheScenarioPanelCarriesTheRecordedBandsAndTheFingerprintUnchanged()
    {
        var assessment = Assessment(assessable: true, bear: 1.25m, baseValue: 2.5m, bull: 3.75m);

        var scenario = PiqExpectationPanel.From(assessment);

        Assert.NotNull(scenario);
        Assert.Equal("EPS", scenario!.ExpectationType);
        Assert.Equal(1.25m, scenario.Bear);
        Assert.Equal(2.5m, scenario.Base);
        Assert.Equal(3.75m, scenario.Bull);
        Assert.Equal(2.5m, scenario.Anchor);
        Assert.Equal(0.75m, scenario.Dispersion);
        Assert.Equal(6, scenario.ExpectationCount);
        Assert.Equal(4, scenario.ResolvedCount);
        Assert.Equal(66.67m, scenario.ResolvedSharePercent);
        Assert.Equal(assessment.EvidenceFingerprint, scenario.EvidenceFingerprint);
        Assert.Equal(assessment.CalculatedAt, scenario.CalculatedAt);
        Assert.Equal(assessment.Rationale, scenario.Rationale);
    }

    [Fact]
    public void ARecordedRealisedVarianceThatIsAbsentStaysAbsent()
    {
        var scenario = PiqExpectationPanel.From(Assessment(assessable: true, bear: 1m, baseValue: 2m, bull: 3m, realised: null));

        Assert.NotNull(scenario);
        Assert.Null(scenario!.RealisedVariancePercent);
    }

    [Fact]
    public void AnAbsentChainProducesAnEmptyTableWithNoNote()
    {
        var table = PiqOptionChainTable.From(null);

        Assert.True(table.IsEmpty);
        Assert.Empty(table.Rows);
        Assert.Null(table.Note);
        Assert.Equal(0, table.CallCount);
        Assert.Equal(0, table.PutCount);
    }

    [Fact]
    public void AnEmptyChainKeepsThePlatformsOwnNote()
    {
        var chain = new OpportunityOptionChain(OpportunityId, "PIQX", 0, [], "No option contract is recorded for this opportunity.");

        var table = PiqOptionChainTable.From(chain);

        Assert.True(table.IsEmpty);
        Assert.Equal("No option contract is recorded for this opportunity.", table.Note);
    }

    [Fact]
    public void TheChainTableKeepsTheRouteOrderRatherThanSortingItAgain()
    {
        var chain = Chain(
            Contract("C-2", "Call", 105m, new DateTime(2026, 12, 18)),
            Contract("C-1", "Call", 100m, new DateTime(2026, 12, 18)),
            Contract("P-1", "Put", 100m, new DateTime(2026, 12, 18)));

        var table = PiqOptionChainTable.From(chain);

        Assert.Equal(new[] { "C-2", "C-1", "P-1" }, table.Rows.Select(row => row.ContractId).ToArray());
    }

    [Fact]
    public void TheChainCountsAreTalliesOfTheRecordedRowsAndAnUnknownTypeIsCountedInNeither()
    {
        var chain = Chain(
            Contract("C-1", "Call", 100m, new DateTime(2026, 12, 18)),
            Contract("C-2", "call", 105m, new DateTime(2026, 12, 18)),
            Contract("P-1", "Put", 100m, new DateTime(2026, 12, 18)),
            Contract("X-1", "Warrant", 100m, new DateTime(2027, 1, 15)));

        var table = PiqOptionChainTable.From(chain);

        Assert.Equal(4, table.Rows.Count);
        Assert.Equal(2, table.CallCount);
        Assert.Equal(1, table.PutCount);
        Assert.Equal(2, table.ExpirationCount);
        Assert.Equal(2, table.StrikeCount);
    }

    [Fact]
    public void EveryRecordedGreekTravelsUnchanged()
    {
        var chain = Chain(Contract("C-1", "Call", 100m, new DateTime(2026, 12, 18)));

        var row = Assert.Single(PiqOptionChainTable.From(chain).Rows);

        Assert.Equal(0.42m, row.ImpliedVolatility);
        Assert.Equal(0.53m, row.Delta);
        Assert.Equal(0.021m, row.Gamma);
        Assert.Equal(-0.05m, row.Theta);
        Assert.Equal(0.11m, row.Vega);
        Assert.Equal(0.03m, row.Rho);
        Assert.Equal(120, row.Volume);
        Assert.Equal(900, row.OpenInterest);
        Assert.Equal(4.5m, row.LastPrice);
    }

    [Fact]
    public void ARiskInventoryOfNothingRecordedSaysSoWithZeroDomainsRatherThanAZeroRisk()
    {
        var inventory = PiqRiskInventory.From(null, null, null);

        Assert.True(inventory.IsEmpty);
        Assert.Equal(0, inventory.DomainsWithRecordedRows);
        Assert.Empty(inventory.ThesisRisks);
        Assert.True(inventory.Chain.IsEmpty);
        Assert.Null(inventory.Scenario);
    }

    [Fact]
    public void AnEmptyChainWithANoteDoesNotCountAsARecordedDomain()
    {
        var inventory = PiqRiskInventory.From(
            null,
            new OpportunityOptionChain(OpportunityId, "PIQX", 0, [], "No option contract is recorded."),
            null);

        Assert.Equal(0, inventory.DomainsWithRecordedRows);
    }

    [Fact]
    public void EachRecordedDomainCountsOnceAndAllThreeCountThree()
    {
        var thesis = Thesis([], Risk("Concentration", RiskSeverity.High, 60m));
        var chain = Chain(Contract("C-1", "Call", 100m, new DateTime(2026, 12, 18)));
        var assessment = Assessment(assessable: true, bear: 1m, baseValue: 2m, bull: 3m);

        Assert.Equal(1, PiqRiskInventory.From(thesis, null, null).DomainsWithRecordedRows);
        Assert.Equal(1, PiqRiskInventory.From(null, chain, null).DomainsWithRecordedRows);
        Assert.Equal(1, PiqRiskInventory.From(null, null, assessment).DomainsWithRecordedRows);
        Assert.Equal(3, PiqRiskInventory.From(thesis, chain, assessment).DomainsWithRecordedRows);
    }

    private static RecordedAssumption Assumption(string statement, string status, decimal confidence, DateTime? evaluatedOn) =>
        new(Guid.NewGuid(), statement, status, confidence, evaluatedOn);

    private static RecordedRisk Risk(string name, string severity, decimal probability) =>
        new(name, "How it would affect the thesis.", severity, probability, "Monitor it.");

    private static RecordedThesis Thesis(
        params RecordedAssumption[] assumptions) =>
        Thesis(assumptions, risk: null);

    private static RecordedThesis Thesis(RecordedAssumption[] assumptions, RecordedRisk? risk) =>
        new(
            Guid.NewGuid(),
            OpportunityId,
            "The recorded thesis statement.",
            70m,
            65m,
            80m,
            ThesisLifecycleState.Monitored,
            [ThesisLifecycleState.Challenged],
            false,
            null,
            assumptions,
            risk is null ? [] : [risk],
            [],
            null,
            []);

    private static RecordedExpectationAssessment Assessment(
        bool assessable,
        decimal? bear,
        decimal? baseValue,
        decimal? bull,
        decimal? realised = 1.5m) =>
        new(
            Guid.NewGuid(),
            OpportunityId,
            "EPS",
            new DateTime(2026, 11, 25, 14, 30, 0, DateTimeKind.Utc),
            assessable,
            2.5m,
            0.75m,
            bear,
            baseValue,
            bull,
            realised,
            66.67m,
            6,
            4,
            "Recorded from six expectations, four of which resolved.",
            "FINGERPRINT-0123456789ABCDEF");

    private static OpportunityOptionChain Chain(params RecordedOptionContract[] contracts) =>
        new(OpportunityId, "PIQX", contracts.Length, contracts, null);

    private static RecordedOptionContract Contract(string contractId, string optionType, decimal strike, DateTime expiration) =>
        new(
            contractId,
            optionType,
            strike,
            expiration,
            2.1m,
            2.4m,
            4.5m,
            120,
            900,
            0.42m,
            0.53m,
            0.021m,
            -0.05m,
            0.11m,
            0.03m);
}
