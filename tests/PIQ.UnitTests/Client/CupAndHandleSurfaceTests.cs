using PIQ.Application.Analytics;
using PIQ.Client.Shared;
using PIQ.Domain.Analytics;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins <c>WAVE-4.10</c> (<c>WI-0260</c>): the overlay the chart draws carries exactly the points the detection served — no
/// computed point, no invented shape — and nothing at all when the detection is not a pattern or is a named absence. The parity
/// facts keep the client's contracts and the server's models from drifting apart.
/// </summary>
public sealed class CupAndHandleSurfaceTests
{
    [Fact]
    public void TheOverlayCarriesExactlyTheServedPointsAndLevels()
    {
        var overlay = PiqCupAndHandleOverlayProjection.From(Detection());

        Assert.NotNull(overlay);
        Assert.Equal(CupAndHandleStates.PivotCleared, overlay!.State);

        // Four measured points, in session order, each the served session and the served price.
        Assert.Equal(4, overlay.Points.Count);
        Assert.Equal(["rimLeft", "bottom", "rimRight", "handleLow"], overlay.Points.Select(point => point.Kind).ToArray());
        Assert.Equal("2026-01-15", overlay.Points[0].Time);
        Assert.Equal(100m, overlay.Points[0].Value);
        Assert.Equal(88m, overlay.Points[1].Value);
        Assert.Equal(94.5m, overlay.Points[3].Value);

        // The pivot and the pattern's own target, exactly as served.
        Assert.Equal(2, overlay.Lines.Count);
        Assert.Equal(100m, overlay.Lines[0].Value);
        Assert.Equal(112m, overlay.Lines[1].Value);
        Assert.Contains("Pattern target", overlay.Lines[1].Label, StringComparison.Ordinal);
    }

    [Fact]
    public void NoPatternAndNoAbsenceDrawNothing()
    {
        Assert.Null(PiqCupAndHandleOverlayProjection.From(null));

        var notAPattern = Detection() with { State = CupAndHandleStates.NotAPattern, FailedCondition = "uShape" };
        Assert.Null(PiqCupAndHandleOverlayProjection.From(notAPattern));

        var absent = Detection() with { Absence = "The record holds 20 sessions and the rule set needs at least 40." };
        Assert.Null(PiqCupAndHandleOverlayProjection.From(absent));
    }

    [Fact]
    public void TheClientCarriesEveryFieldTheServerServes()
    {
        AssertSameShape(typeof(PIQ.Client.Shared.CupAndHandleDetection), typeof(CupAndHandleModel));
        AssertSameShape(typeof(PIQ.Client.Shared.CupAndHandleGeometry), typeof(PIQ.Domain.Analytics.CupAndHandleGeometry));
        AssertSameShape(typeof(PIQ.Client.Shared.CupAndHandleProjections), typeof(PIQ.Domain.Analytics.CupAndHandleProjections));
        AssertSameShape(typeof(PIQ.Client.Shared.CupAndHandleTolerance), typeof(PIQ.Domain.Analytics.CupAndHandleTolerance));
        AssertSameShape(typeof(PIQ.Client.Shared.CupAndHandleRead), typeof(PIQ.Application.Analytics.CupAndHandleRead));
    }

    private static CupAndHandleDetection Detection() =>
        new(
            CupAndHandleStates.PivotCleared,
            new(
                100m,
                new DateTime(2026, 1, 15),
                100m,
                new DateTime(2026, 4, 15),
                88m,
                new DateTime(2026, 2, 25),
                12m,
                0.12m,
                90,
                7,
                0.1765m,
                94.5m,
                new DateTime(2026, 5, 1),
                18,
                0.4583m,
                0.6m,
                100m,
                true,
                3m),
            new(112m, 0.055m, true, "The pattern's own projections."),
            null,
            "cup-and-handle",
            1,
            new string('a', 64),
            [new(CupAndHandleRuleSet.BreakoutVolumeRatio, 1.40m, "document")],
            new string('b', 64),
            120,
            "A cup-and-handle state is a measurement.",
            null);

    private static void AssertSameShape(Type client, Type server)
    {
        var clientNames = client.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var serverNames = server.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(serverNames, clientNames);
    }
}
