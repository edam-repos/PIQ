using System.Reflection;
using System.Text.Json;
using PIQ.Application.Analytics;
using PIQ.Client.Shared;
using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Proves <c>WAVE-4.7</c> (<c>WI-0252</c>, <c>WI-0290</c>): the client binds the valuation surface the API serves — the recorded
/// assessment, the maximum price with the distance, the nine-cell grid, the staged plan and the inputs — and derives no number of
/// its own (<c>DEC-035</c>). The parity facts keep the client's contracts and the server's models from drifting apart.
/// </summary>
public sealed class ValuationSurfaceContractTests
{
    private const string Payload = """
        {
          "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
          "symbol": "PIQX",
          "assessment": {
            "assessmentId": "6a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d",
            "opportunityId": "0f8fad5b-d9cb-469f-a165-70867728950e",
            "assumptionSetId": "1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d",
            "assumptionSetVersion": 2,
            "assumptionSetFingerprint": "9f2c4a1d5b7e8c0a3d6f9b2e5c8a1d4f7b0e3c6a9d2f5b8e1c4a7d0f3b6e9c2a",
            "isAssessable": true,
            "bearComposite": 400.0,
            "baseComposite": 491.7153,
            "bullComposite": 600.0,
            "weightedValue": 495.8577,
            "scenarioCount": 3,
            "probabilityMass": 1.0,
            "dispersion": 70.7107,
            "rangeLow": 400.0,
            "rangeHigh": 600.0,
            "disagreement": 20.0,
            "disagreementPercent": 4.0674,
            "baseMethodCount": 3,
            "floorPerShare": 200.0,
            "scenarios": [
              {
                "kind": "Base",
                "probability": 0.5,
                "methods": [
                  { "method": "PeerMultiples", "label": "P/E (trailing twelve months)", "weight": 0.4, "perShareValue": 900.0, "absence": null },
                  { "method": "AssetBased", "label": "Liquidation floor", "weight": 0.0, "perShareValue": 200.0, "absence": null }
                ],
                "composite": 491.7153,
                "methodCount": 3,
                "weightedShare": 1.0,
                "absence": null
              }
            ],
            "evidenceFingerprint": "0a1b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2e3f4a5b6c7d8e9f0a1b",
            "rationale": "The FY2026 model.",
            "author": "Development Analyst",
            "calculatedAt": "2026-12-14T11:18:35+00:00"
          },
          "absence": null,
          "note": "A recorded assessment is arithmetic over the analyst's own inputs.",
          "maximumPrice": {
            "isAssessable": true,
            "weightedValue": 495.8577,
            "marginOfSafety": 0.2,
            "maximumPrice": 396.6862,
            "scenarios": [
              { "kind": "Base", "composite": 491.7153, "maximumPrice": 393.3722 }
            ],
            "lastClose": 400.0,
            "lastSession": "2026-01-05T00:00:00",
            "distanceAmount": -3.3138,
            "distancePercent": -0.8285,
            "distanceDirection": "below",
            "distanceStatement": "The maximum price of 396.6862 sits 0.8285% below the last recorded close of 400.0000.",
            "guidance": "PIQ 09 §5.4 states two bands as guidance only — 10–15% and 25–35%.",
            "disclosure": "The maximum price is the multiplication of the analyst's own inputs and the platform recommends nothing.",
            "basis": "The margin of safety authored in assumption set version 2.",
            "note": "A maximum price is a composite less the margin of safety its author stated.",
            "refusal": null
          },
          "sensitivity": {
            "kind": "Base",
            "cells": [
              { "discountDeltaBasisPoints": -100, "terminalGrowthDeltaBasisPoints": -50, "discountRate": 0.09, "terminalGrowthRate": 0.02, "perShareValue": 380.0, "changePercent": -3.0, "isBaseCell": false, "absence": null },
              { "discountDeltaBasisPoints": 0, "terminalGrowthDeltaBasisPoints": 0, "discountRate": 0.1, "terminalGrowthRate": 0.025, "perShareValue": 393.3722, "changePercent": 0.0, "isBaseCell": true, "absence": null },
              { "discountDeltaBasisPoints": 100, "terminalGrowthDeltaBasisPoints": 50, "discountRate": 0.11, "terminalGrowthRate": 0.03, "perShareValue": 410.0, "changePercent": 4.2, "isBaseCell": false, "absence": null }
            ],
            "assessableCells": 9,
            "basePerShareValue": 393.3722,
            "minimumChangePercent": -11.8716,
            "maximumChangePercent": 15.5278,
            "note": "Nine cells over the discount rate ±100 basis points.",
            "basis": "The record's trailing-twelve-month figures and the analyst's authored set version 2.",
            "absence": null
          },
          "disclosure": "The maximum price is the multiplication of the analyst's own inputs and the platform recommends nothing."
        }
        """;

    [Fact]
    public void TheValuationReadBindsEveryRecordedNumberAndTheDisclosure()
    {
        var read = JsonSerializer.Deserialize<ValuationRead>(Payload, PiqClientJson.Options);

        Assert.NotNull(read);
        Assert.Equal("PIQX", read!.Symbol);
        Assert.Null(read.Absence);
        Assert.Contains("recommends nothing", read.Disclosure, StringComparison.Ordinal);

        var assessment = read.Assessment;
        Assert.NotNull(assessment);
        Assert.Equal(2, assessment!.AssumptionSetVersion);
        Assert.Equal(491.7153m, assessment.BaseComposite);
        Assert.Equal(495.8577m, assessment.WeightedValue);
        Assert.Equal(200m, assessment.FloorPerShare);
        Assert.Equal("Base", assessment.Scenarios[0].Kind);
        Assert.Equal(900m, assessment.Scenarios[0].Methods[0].PerShareValue);
        Assert.Equal(0m, assessment.Scenarios[0].Methods[1].Weight);

        var maximum = read.MaximumPrice;
        Assert.NotNull(maximum);
        Assert.Equal(396.6862m, maximum!.MaximumPrice);
        Assert.Equal(400m, maximum.LastClose);
        Assert.Equal(-3.3138m, maximum.DistanceAmount);
        Assert.Equal("below", maximum.DistanceDirection);
        Assert.Equal(393.3722m, maximum.Scenarios[0].MaximumPrice);

        var sensitivity = read.Sensitivity;
        Assert.NotNull(sensitivity);
        Assert.Equal(9, sensitivity!.AssessableCells);
        Assert.Equal(3, sensitivity.Cells.Count);
        Assert.True(sensitivity.Cells[1].IsBaseCell);
        Assert.Equal(393.3722m, sensitivity.BasePerShareValue);
    }

    [Fact]
    public void TheClientCarriesEveryFieldTheServerServes()
    {
        // The parity check the contract exists for: a field added to the server's read and not to the client's is a page that
        // silently drops it. Names are compared, because the JSON names are what travel.
        AssertSameShape(typeof(ValuationRead), typeof(ValuationAssessmentRead));
        AssertSameShape(typeof(ValuationAssessment), typeof(ValuationAssessmentModel));
        AssertSameShape(typeof(PIQ.Client.Shared.ValuationSpectrumScenario), typeof(PIQ.Domain.Analytics.ValuationSpectrumScenario));
        AssertSameShape(typeof(ValuationMaximumPrice), typeof(ValuationMaximumPriceModel));
        AssertSameShape(typeof(ValuationSensitivity), typeof(ValuationSensitivityModel));
        AssertSameShape(typeof(ValuationPlanRead), typeof(ValuationExecutionPlanRead));
        AssertSameShape(typeof(ValuationPlan), typeof(ValuationExecutionPlanModel));
        AssertSameShape(typeof(ValuationInputs), typeof(ValuationInputsModel));
    }

    [Fact]
    public void TheClientComputesNoValuationNumber()
    {
        // A contract fact for DEC-035: the client's valuation types are records of what the server sent. No method on them
        // returns a number other than a property accessor, so there is nowhere for a second calculation to hide.
        foreach (var type in new[]
                 {
                     typeof(ValuationRead),
                     typeof(ValuationAssessment),
                     typeof(ValuationMaximumPrice),
                     typeof(ValuationSensitivity),
                     typeof(ValuationPlan),
                     typeof(ValuationInputs),
                 })
        {
            var arithmetic = type
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Where(method => method.Name != nameof(GetHashCode))
                .Where(method => method.ReturnType == typeof(decimal) || method.ReturnType == typeof(decimal?) ||
                                 method.ReturnType == typeof(double) || method.ReturnType == typeof(int));

            Assert.Empty(arithmetic);
        }
    }

    private static void AssertSameShape(Type client, Type server)
    {
        var clientNames = client.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var serverNames = server.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(serverNames, clientNames);
    }
}
