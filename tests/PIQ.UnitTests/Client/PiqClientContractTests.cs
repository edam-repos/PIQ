using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Client.Shared;
using PIQ.Domain.Analytics;
using PIQ.Domain.Models;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves the client reads the API's dialect rather than a dialect of its own: enums arrive as names, an absent value
/// stays absent, an empty page is an empty list rather than a null, and a recorded number is read as recorded.
/// </summary>
public sealed class PiqClientContractTests
{
    private const string OneOpportunity = """
        {
          "items": [
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "companyName": "PIQ Holdings",
              "exchange": "NASDAQ",
              "sector": "Technology",
              "industry": "Software",
              "isActive": true,
              "thesis": {
                "thesisId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
                "thesisStatement": "Recurring revenue compounds faster than the sector.",
                "confidenceScore": 81.5,
                "predictabilityScore": 64.0,
                "thesisHealthScore": 49.0,
                "lifecycleState": "Monitored",
                "requiresHumanReview": false,
                "assumptionCount": 4,
                "riskCount": 2,
                "catalystCount": 3,
                "lastHealthAssessmentAt": null
              }
            }
          ],
          "totalCount": 1,
          "skip": 0,
          "take": 50
        }
        """;

    [Fact]
    public void TheLifecycleStateArrivesAsAName()
    {
        var page = JsonSerializer.Deserialize<OpportunityPage>(OneOpportunity, PiqClientJson.Options);

        Assert.NotNull(page);
        var summary = Assert.Single(page!.Items);
        Assert.Equal(ThesisLifecycleState.Monitored, summary.Thesis.LifecycleState);
    }

    [Fact]
    public void ARecordedScoreIsReadExactlyAsThePlatformStoredIt()
    {
        var page = JsonSerializer.Deserialize<OpportunityPage>(OneOpportunity, PiqClientJson.Options)!;
        var thesis = page.Items[0].Thesis;

        Assert.Equal(81.5m, thesis.ConfidenceScore);
        Assert.Equal(64.0m, thesis.PredictabilityScore);
        Assert.Equal(49.0m, thesis.ThesisHealthScore);
        Assert.Equal(4, thesis.AssumptionCount);
    }

    [Fact]
    public void AnAbsentAssessmentStaysAbsent()
    {
        var page = JsonSerializer.Deserialize<OpportunityPage>(OneOpportunity, PiqClientJson.Options)!;

        Assert.Null(page.Items[0].Thesis.LastHealthAssessmentAt);
    }

    [Fact]
    public void AnEmptyPageIsAnEmptyListRatherThanNull()
    {
        const string empty = """
            { "items": [], "totalCount": 0, "skip": 0, "take": 50 }
            """;

        var page = JsonSerializer.Deserialize<OpportunityPage>(empty, PiqClientJson.Options)!;

        Assert.NotNull(page.Items);
        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public void ANumberWhereANameBelongsIsRefusedRatherThanSilentlyDefaulted()
    {
        // A numeric enum would land on the default member and silently mean "Created" — the failure mode the wave's
        // constraint 3 warns about, and the reason the client's options register a name-only enum converter. The API
        // serializes names, so the numeric shape is refused here rather than defaulted to a member nobody recorded.
        const string numeric = """
            { "items": [ { "thesis": { "thesisId": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "thesisStatement": "x",
              "confidenceScore": 1, "predictabilityScore": 1, "thesisHealthScore": 1, "lifecycleState": 2,
              "requiresHumanReview": false, "assumptionCount": 0, "riskCount": 0, "catalystCount": 0 } } ],
              "totalCount": 1, "skip": 0, "take": 50 }
            """;

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OpportunityPage>(numeric, PiqClientJson.Options));
    }

    [Fact]
    public void TheClientSpeaksTheSameJsonDialectAsTheApi()
    {
        Assert.Contains(PiqClientJson.Options.Converters, converter => converter is JsonStringEnumConverter);
        Assert.Equal(JsonNamingPolicy.CamelCase, PiqClientJson.Options.PropertyNamingPolicy);
        Assert.True(PiqClientJson.Options.PropertyNameCaseInsensitive);
    }

    [Fact]
    public void AnUnscoredDimensionKeepsItsReasonAndThePlatformCountIsNotRetalliedHere()
    {
        const string scorecard = """
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "isAssessable": true,
              "availableDimensionCount": 6,
              "opportunityScore": 61.25,
              "riskScore": 38.5,
              "confidenceScore": 71.0,
              "predictabilityScore": 55.5,
              "eventSensitivityScore": 40.0,
              "thesisHealthScore": 49.0,
              "rationale": "Six of seven dimensions could be scored from the recorded evidence.",
              "dimensions": [
                { "dimension": "MarketStructure", "isAvailable": true, "score": 62.5, "rationale": "Recorded trend.", "evidence": [ "close 190" ] },
                { "dimension": "SecurityStrength", "isAvailable": true, "score": 70.0, "rationale": "Recorded margin.", "evidence": [] },
                { "dimension": "TechnicalConfirmation", "isAvailable": true, "score": 58.0, "rationale": "Recorded momentum.", "evidence": [] },
                { "dimension": "ContractQuality", "isAvailable": false, "score": 0, "rationale": "No option contract is recorded.", "evidence": [] },
                { "dimension": "RiskReward", "isAvailable": true, "score": 55.0, "rationale": "Recorded reward.", "evidence": [] },
                { "dimension": "HistoricalAnalogue", "isAvailable": true, "score": 64.0, "rationale": "Recorded analogues.", "evidence": [] },
                { "dimension": "ThesisIntegrity", "isAvailable": true, "score": 49.0, "rationale": "Health score.", "evidence": [] }
              ]
            }
            """;

        var read = JsonSerializer.Deserialize<OpportunityScorecard>(scorecard, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Equal(7, read!.Dimensions.Count);
        Assert.Equal(6, read.AvailableDimensionCount);
        Assert.Equal(6, read.Dimensions.Where(dimension => dimension.IsAvailable).Count());

        var unscored = read.Dimensions.Single(dimension => !dimension.IsAvailable);
        Assert.Equal(MoifDimension.ContractQuality, unscored.Dimension);
        Assert.Equal("No option contract is recorded.", unscored.Rationale);
        Assert.Equal(49.0m, read.ThesisHealthScore);
    }

    [Fact]
    public void AnAbsentThesisHealthScoreStaysNull()
    {
        const string scorecard = """
            { "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "isAssessable": false,
              "availableDimensionCount": 0, "opportunityScore": 0, "riskScore": 0, "confidenceScore": 0,
              "predictabilityScore": 0, "eventSensitivityScore": 0, "thesisHealthScore": null,
              "rationale": "No dimension could be scored.", "dimensions": [] }
            """;

        var read = JsonSerializer.Deserialize<OpportunityScorecard>(scorecard, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Null(read!.ThesisHealthScore);
        Assert.Equal(0, read.AvailableDimensionCount);
        Assert.Empty(read.Dimensions);
    }

    [Fact]
    public void AnEmptyBarSeriesCarriesThePlatformsNote()
    {
        const string series = """
            { "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "totalRecordedBars": 0,
              "bars": [], "note": "No daily bar is recorded for this opportunity." }
            """;

        var read = JsonSerializer.Deserialize<OpportunityBarSeries>(series, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Empty(read!.Bars);
        Assert.Equal("No daily bar is recorded for this opportunity.", read.Note);
    }

    [Fact]
    public void RecordedBarsAreReadOldestFirstWithTheirRecordedPrices()
    {
        const string series = """
            { "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "totalRecordedBars": 2,
              "bars": [
                { "tradingDate": "2026-11-18T00:00:00", "open": 188.0, "high": 191.0, "low": 187.5, "close": 189.0, "volume": 1000000 },
                { "tradingDate": "2026-11-19T00:00:00", "open": 189.0, "high": 192.0, "low": 188.5, "close": 190.25, "volume": 1200000 }
              ],
              "note": null }
            """;

        var read = JsonSerializer.Deserialize<OpportunityBarSeries>(series, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Null(read!.Note);
        Assert.Equal(2, read.Bars.Count);
        Assert.Equal(190.25m, read.Bars[^1].Close);
        Assert.Equal(1200000L, read.Bars[^1].Volume);
        Assert.True(read.Bars[0].TradingDate < read.Bars[1].TradingDate);
    }

    [Fact]
    public void TheMovingAverageSectionIsReadWithItsWindowLabelAndEvidence()
    {
        // The wire shape the platform serves after WI-0102: the label is the platform's, the evidence travels with the
        // point, and a point the platform could not compute is simply absent (DEC-078, DEC-079, DEC-080).
        const string series = """
            { "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "totalRecordedBars": 12,
              "bars": [
                { "tradingDate": "2026-11-18T00:00:00", "open": 188.0, "high": 191.0, "low": 187.5, "close": 189.0, "volume": 1000000 }
              ],
              "note": null,
              "movingAverage": {
                "window": 4, "label": "MA-4", "sessionsRead": 6, "computablePoints": 1,
                "points": [
                  { "tradingDate": "2026-11-18T00:00:00", "value": 106.5,
                    "windowFirstSession": "2026-11-12T00:00:00", "windowLastSession": "2026-11-18T00:00:00",
                    "windowSessions": 4, "evidenceFingerprint": "abc123" }
                ],
                "note": null } }
            """;

        var read = JsonSerializer.Deserialize<OpportunityBarSeries>(series, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.NotNull(read!.MovingAverage);
        Assert.Equal(4, read.MovingAverage!.Window);
        Assert.Equal("MA-4", read.MovingAverage.Label);
        Assert.Equal(6, read.MovingAverage.SessionsRead);
        Assert.Equal(1, read.MovingAverage.ComputablePoints);

        var point = Assert.Single(read.MovingAverage.Points);
        Assert.Equal(106.5m, point.Value);
        Assert.Equal(4, point.WindowSessions);
        Assert.Equal("abc123", point.EvidenceFingerprint);
        Assert.True(point.WindowFirstSession < point.TradingDate);

        // A read that carried no section is an absence, not a zero-valued line.
        Assert.Null(JsonSerializer
            .Deserialize<OpportunityBarSeries>(
                """{ "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e", "symbol": "PIQX", "totalRecordedBars": 0, "bars": [], "note": "none" }""",
                PiqClientJson.Options)!
            .MovingAverage);
    }

    [Fact]
    public void AnUnparsedEventPayloadKeepsTheFlagThatSaysSo()
    {
        const string row = """
            { "id": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "opportunityId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
              "eventType": "CorporateEvent", "eventTimestamp": "2026-11-18T14:30:00", "source": "sec-edgar",
              "payload": "an unreadable body", "payloadParsed": false, "createdAt": "2026-11-18T14:31:00" }
            """;

        var read = JsonSerializer.Deserialize<RecordedEventMetadata>(row, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.False(read!.PayloadParsed);
        Assert.Equal("sec-edgar", read.Source);
        Assert.Equal(Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"), read.OpportunityId);
    }

    [Fact]
    public void ARecordedThesisReadsItsAssumptionsAndItsAssessment()
    {
        const string thesis = """
            {
              "thesisId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "thesisStatement": "Recurring revenue compounds faster than the sector.",
              "confidenceScore": 81.5, "predictabilityScore": 64.0, "thesisHealthScore": 49.0,
              "lifecycleState": "Monitored", "availableTransitions": [ "Validated" ],
              "requiresHumanReview": true, "lastHealthAssessmentAt": "2026-11-20T09:00:00",
              "assumptions": [
                { "assumptionId": "1c9e6679-7425-40de-944b-e07fc1f90ae7", "statement": "Gross margin stays above 40%.",
                  "validationStatus": "Challenged", "confidenceScore": 42.5, "lastEvaluatedDate": "2026-11-19T00:00:00" }
              ],
              "risks": [ { "name": "Customer concentration", "description": "Two buyers.", "severity": "High", "probabilityPercent": 30.0, "mitigation": "Monitor." } ],
              "catalysts": [ { "name": "Q4 print", "description": "Earnings.", "expectedDate": "2027-01-28T00:00:00", "potentialImpact": "Positive" } ],
              "latestAssessment": {
                "assessmentId": "2c9e6679-7425-40de-944b-e07fc1f90ae7", "thesisHealthScore": 49.0, "isAssessable": true,
                "requiresHumanReview": true, "assumptionCount": 1, "validatedCount": 0, "challengedCount": 1,
                "contradictedCount": 0, "unverifiedCount": 0, "evidenceFingerprint": "0123456789abcdef",
                "rationale": "One assumption is challenged.", "assessedAt": "2026-11-20T09:00:00"
              },
              "transitions": []
            }
            """;

        var read = JsonSerializer.Deserialize<RecordedThesis>(thesis, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Equal(ThesisLifecycleState.Monitored, read!.LifecycleState);
        Assert.True(read.RequiresHumanReview);
        Assert.Equal("Challenged", Assert.Single(read.Assumptions).ValidationStatus);
        Assert.Equal(42.5m, read.Assumptions[0].ConfidenceScore);
        Assert.True(read.LatestAssessment!.IsAssessable);
        Assert.Equal(1, read.LatestAssessment.ChallengedCount);
        Assert.Empty(read.Transitions);
    }

    [Fact]
    public void ARecordedAttributionKeepsItsStrategyAsANameAndItsAbsentSharpeAsAnAbsence()
    {
        const string attribution = """
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "latest": {
                "measurementDate": "2026-11-20T00:00:00Z",
                "strategy": "CoveredCall",
                "capitalGainReturn": 4.25,
                "premiumIncomeReturn": 1.75,
                "dividendReturn": 0.5,
                "totalReturn": 6.5,
                "sharpeRatio": null,
                "maxDrawdown": 8.75,
                "componentsReconcile": true,
                "rationale": "Capital gain plus premium plus dividends.",
                "evidence": [ "TradeBars: 250 sessions" ]
              },
              "history": [
                {
                  "measurementDate": "2026-11-20T00:00:00Z",
                  "strategy": "CoveredCall",
                  "capitalGainReturn": 4.25,
                  "premiumIncomeReturn": 1.75,
                  "dividendReturn": 0.5,
                  "totalReturn": 6.5,
                  "sharpeRatio": null,
                  "maxDrawdown": 8.75,
                  "componentsReconcile": true,
                  "rationale": "Capital gain plus premium plus dividends.",
                  "evidence": [ "TradeBars: 250 sessions" ]
                }
              ]
            }
            """;

        var read = JsonSerializer.Deserialize<PerformanceAttributionState>(attribution, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Equal(PositionStrategy.CoveredCall, read!.Latest!.Strategy);
        Assert.Null(read.Latest.SharpeRatio);
        Assert.Equal(6.5m, read.Latest.TotalReturn);
        Assert.Equal(4.25m, read.Latest.CapitalGainReturn);
        Assert.Single(read.History);
    }

    [Fact]
    public void AnEmptyOptionChainCarriesThePlatformsNoteRatherThanNulls()
    {
        const string chain = """
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "totalRecordedContracts": 0,
              "contracts": [],
              "note": "No option contract is recorded for this opportunity."
            }
            """;

        var read = JsonSerializer.Deserialize<OpportunityOptionChain>(chain, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Empty(read!.Contracts);
        Assert.Equal(0, read.TotalRecordedContracts);
        Assert.Equal("No option contract is recorded for this opportunity.", read.Note);
    }

    [Fact]
    public void ARecordedContractKeepsItsRecordedVolatilityAndGreeks()
    {
        const string chain = """
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "totalRecordedContracts": 1,
              "contracts": [
                {
                  "contractId": "PIQX-2027-01-15-C-100",
                  "optionType": "Call",
                  "strike": 100.0,
                  "expirationDate": "2027-01-15T00:00:00Z",
                  "bid": 4.10,
                  "ask": 4.30,
                  "lastPrice": 4.20,
                  "volume": 1200,
                  "openInterest": 5400,
                  "impliedVolatility": 0.3125,
                  "delta": 0.61,
                  "gamma": 0.021,
                  "theta": -0.014,
                  "vega": 0.118,
                  "rho": 0.019
                }
              ],
              "note": null
            }
            """;

        var read = JsonSerializer.Deserialize<OpportunityOptionChain>(chain, PiqClientJson.Options);

        var contract = Assert.Single(read!.Contracts);
        Assert.Equal("Call", contract.OptionType);
        Assert.Equal(100.0m, contract.Strike);
        Assert.Equal(0.3125m, contract.ImpliedVolatility);
        Assert.Equal(0.61m, contract.Delta);
        Assert.Null(read.Note);
    }

    [Fact]
    public void AGroupBindsItsMembersWithTheirSymbolsAndNames()
    {
        // WAVE-4.16-Refinement (WI-0285): the editor lists a group's members from the group's own read, so the payload has
        // to carry the name beside the identifier — and the ids stay available as a projection for the callers that ask
        // only "is this ticker in it".
        const string group = """
            {
              "groupId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
              "name": "Banks",
              "description": "the four I follow",
              "state": "Active",
              "createdBy": "Development Portfolio Manager",
              "createdAt": "2026-12-13T19:45:00+00:00",
              "members": [
                {
                  "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
                  "symbol": "AAPL",
                  "companyName": "Apple Inc."
                }
              ],
              "retiredReason": null
            }
            """;

        var read = JsonSerializer.Deserialize<PIQ.Client.Shared.TickerGroup>(group, PiqClientJson.Options);

        Assert.NotNull(read);
        var member = Assert.Single(read!.Members);
        Assert.Equal("AAPL", member.Symbol);
        Assert.Equal("Apple Inc.", member.CompanyName);
        Assert.Equal(1, read.MemberCount);
        Assert.Equal([member.OpportunityId], read.MemberOpportunityIds);
    }
}