using System.Text.Json;
using System.Text.Json.Serialization;
using PIQ.Client.Shared;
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
}
