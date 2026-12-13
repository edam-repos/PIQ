using System.Text.Json;
using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves <c>WAVE-4.3</c> (<c>WI-0244</c>): the client binds the assumption read the API serves — the set, its three
/// scenarios and its authored peers — and binds the named absence rather than inventing an empty set.
/// </summary>
public sealed class ValuationAssumptionContractTests
{
    private const string Payload = """
        {
          "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
          "symbol": "PIQX",
          "active": {
            "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
            "version": 2,
            "fingerprint": "9f2c4a1d5b7e8c0a3d6f9b2e5c8a1d4f7b0e3c6a9d2f5b8e1c4a7d0f3b6e9c2a",
            "author": "Development Portfolio Manager",
            "authoredAt": "2026-12-13T19:45:00+00:00",
            "reason": "Restated after the FY2026 10-K.",
            "horizonYears": 5,
            "terminalGrowthRate": 0.025,
            "marginOfSafety": 0.2,
            "preferredEquity": 0,
            "intangibles": 125000000.0,
            "peerMultipleWeight": 0.4,
            "discountedCashFlowWeight": 0.4,
            "dividendDiscountWeight": 0.2,
            "scenarios": [
              {
                "kind": "Bear",
                "probability": 0.25,
                "growthRate": 0.02,
                "discountRate": 0.09,
                "peerMultiple": 18.0,
                "dividendGrowthRate": 0.01
              },
              {
                "kind": "Base",
                "probability": 0.5,
                "growthRate": 0.08,
                "discountRate": 0.1,
                "peerMultiple": 22.5,
                "dividendGrowthRate": 0.03
              },
              {
                "kind": "Bull",
                "probability": 0.25,
                "growthRate": 0.15,
                "discountRate": 0.11,
                "peerMultiple": 27.0,
                "dividendGrowthRate": 0.05
              }
            ],
            "peers": [
              {
                "symbol": "WING",
                "metric": "P/E",
                "multiple": 31.25,
                "source": "Company filings, FY2026",
                "asOf": "2026-11-30T00:00:00",
                "caveat": "Wingstop has higher growth; franchise mix differs."
              }
            ]
          },
          "versions": [
            {
              "version": 1,
              "author": "Development Portfolio Manager",
              "authoredAt": "2026-12-13T18:00:00+00:00",
              "reason": "Initial statement.",
              "supersededAt": "2026-12-13T19:45:00+00:00",
              "supersededBy": "Development Portfolio Manager",
              "fingerprint": "1a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d7e8f9a0b1c2d3e4f5a6b7c8d9e0f1a2b",
              "isCurrent": false
            },
            {
              "version": 2,
              "author": "Development Portfolio Manager",
              "authoredAt": "2026-12-13T19:45:00+00:00",
              "reason": "Restated after the FY2026 10-K.",
              "supersededAt": null,
              "supersededBy": null,
              "fingerprint": "9f2c4a1d5b7e8c0a3d6f9b2e5c8a1d4f7b0e3c6a9d2f5b8e1c4a7d0f3b6e9c2a",
              "isCurrent": true
            }
          ],
          "absence": null,
          "note": "These parameters are the analyst's."
        }
        """;

    [Fact]
    public void TheSetBindsWithItsThreeScenariosAndItsAuthoredPeers()
    {
        var read = JsonSerializer.Deserialize<ValuationAssumptions>(Payload, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Null(read!.Absence);
        Assert.Equal("PIQX", read.Symbol);

        var set = read.Active;
        Assert.NotNull(set);
        Assert.Equal(2, set!.Version);
        Assert.Equal(5, set.HorizonYears);
        Assert.Equal(0.2m, set.MarginOfSafety);
        Assert.Equal(125000000.0m, set.Intangibles);

        Assert.Equal(["Bear", "Base", "Bull"], set.Scenarios.Select(scenario => scenario.Kind).ToArray());
        Assert.Equal(0.5m, set.Scenarios[1].Probability);
        Assert.Equal(22.5m, set.Scenarios[1].PeerMultiple);

        var peer = Assert.Single(set.Peers);
        Assert.Equal("WING", peer.Symbol);
        Assert.Equal("P/E", peer.Metric);
        Assert.Equal("Wingstop has higher growth; franchise mix differs.", peer.Caveat);
        Assert.Equal(new DateTime(2026, 11, 30), peer.AsOf);
    }

    [Fact]
    public void TheVersionHistoryBindsAndTheCurrentVersionIsTheOneWithoutASupersession()
    {
        var read = JsonSerializer.Deserialize<ValuationAssumptions>(Payload, PiqClientJson.Options)!;

        Assert.Equal(2, read.Versions.Count);
        Assert.False(read.Versions[0].IsCurrent);
        Assert.NotNull(read.Versions[0].SupersededAt);
        Assert.True(read.Versions[1].IsCurrent);
        Assert.Null(read.Versions[1].SupersededBy);
        Assert.Equal(read.Active!.Fingerprint, read.Versions[1].Fingerprint);
    }

    [Fact]
    public void TheNamedAbsenceBindsAsAnAbsenceAndNotAsAnEmptySet()
    {
        const string Absent = """
            {
              "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
              "symbol": "PIQX",
              "active": null,
              "versions": [],
              "absence": "No assumption set is recorded for this opportunity.",
              "note": "The platform states none of these numbers itself."
            }
            """;

        var read = JsonSerializer.Deserialize<ValuationAssumptions>(Absent, PiqClientJson.Options)!;

        Assert.Null(read.Active);
        Assert.Empty(read.Versions);
        Assert.NotNull(read.Absence);
        Assert.Contains("No assumption set", read.Absence!, StringComparison.Ordinal);
    }
}
