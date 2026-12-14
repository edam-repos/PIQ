using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One tolerance of the cup-and-handle rule set (<c>WAVE-4.9</c>, <c>WI-0257</c>): its value and where it came from —
/// <c>document</c> when PIQ 09 §3.5 states it, <c>platform</c> when the document leaves it open.
/// </summary>
/// <param name="Name">The tolerance's name, as the rules use it.</param>
/// <param name="Value">Its value.</param>
/// <param name="Source"><c>document</c> or <c>platform</c>.</param>
public sealed record CupAndHandleTolerance(string Name, decimal Value, string Source);

/// <summary>
/// The cup-and-handle rule set (<c>WAVE-4.9</c>, <c>WI-0257</c>, <c>DEC-187</c>): every tolerance PIQ 09 §3.5 states and every
/// one it leaves open, each attributed, with an identity, a version and a fingerprint that changes when a value does.
/// </summary>
/// <remarks>
/// <para>
/// <b>Nothing is a hidden constant.</b> The document's four numbers are its own — the handle retraces <b>⅓ to ½</b> of the cup
/// depth, the breakout carries <b>+40%</b> over the 50-session average, the stop sits <b>5% to 8%</b> below the pivot, and the
/// target is <b>pivot + depth</b>. The depth floor, the minimum sessions, the rim symmetry, the U-shape proximity, the prior
/// uptrend, the handle's length and the declining-volume ratio are the <b>platform's</b> and are marked so.
/// </para>
/// <para>
/// <b>An override is a new rule set.</b> <see cref="With"/> returns a copy whose fingerprint differs, so an answer can always
/// name the values it actually used and a report can be reproduced from the rule set it names.
/// </para>
/// </remarks>
public sealed class CupAndHandleRuleSet
{
    /// <summary>The source label for a tolerance the document states.</summary>
    public const string DocumentSource = "document";

    /// <summary>The source label for a tolerance the platform chose.</summary>
    public const string PlatformSource = "platform";

    /// <summary>Lower bound of the document's handle-retracement band (⅓).</summary>
    public const string HandleRetracementLow = "handleRetracementLow";

    /// <summary>Upper bound of the document's handle-retracement band (½).</summary>
    public const string HandleRetracementHigh = "handleRetracementHigh";

    /// <summary>The document's breakout-volume ratio (+40%).</summary>
    public const string BreakoutVolumeRatio = "breakoutVolumeRatio";

    /// <summary>Lower bound of the document's stop-distance band.</summary>
    public const string StopDistanceLow = "stopDistanceLow";

    /// <summary>Upper bound of the document's stop-distance band.</summary>
    public const string StopDistanceHigh = "stopDistanceHigh";

    /// <summary>The platform's rim-symmetry tolerance.</summary>
    public const string RimSymmetryTolerance = "rimSymmetryTolerance";

    /// <summary>The platform's minimum cup depth, as a share of the rim.</summary>
    public const string MinimumCupDepth = "minimumCupDepth";

    /// <summary>The platform's minimum sessions between the two rims.</summary>
    public const string MinimumCupSessions = "minimumCupSessions";

    /// <summary>The platform's U-shape proximity to the bottom.</summary>
    public const string UShapeProximity = "uShapeProximity";

    /// <summary>The platform's minimum sessions inside that proximity.</summary>
    public const string MinimumUShapeSessions = "minimumUShapeSessions";

    /// <summary>The platform's minimum rise into the left rim.</summary>
    public const string MinimumPriorUptrend = "minimumPriorUptrend";

    /// <summary>The platform's shortest handle.</summary>
    public const string HandleLengthMin = "handleLengthMin";

    /// <summary>The platform's longest handle.</summary>
    public const string HandleLengthMax = "handleLengthMax";

    /// <summary>The platform's declining-volume ceiling: handle mean ÷ cup's last-third mean.</summary>
    public const string HandleVolumeRatio = "handleVolumeRatio";

    /// <summary>The platform's window: sessions read, most recent last.</summary>
    public const string WindowSessions = "windowSessions";

    /// <summary>The platform's minimum number of sessions a detection needs at all.</summary>
    public const string MinimumWindowSessions = "minimumWindowSessions";

    private CupAndHandleRuleSet(
        string identity,
        int version,
        IReadOnlyList<CupAndHandleTolerance> tolerances)
    {
        Identity = identity;
        Version = version;
        Tolerances = tolerances;
        Fingerprint = Digest(identity, version, tolerances);
    }

    /// <summary>The rule set's identity, served with every answer.</summary>
    public string Identity { get; }

    /// <summary>The rule set's version.</summary>
    public int Version { get; }

    /// <summary>Every tolerance, in the rules' fixed order.</summary>
    public IReadOnlyList<CupAndHandleTolerance> Tolerances { get; }

    /// <summary>Digest of exactly the identity, the version and every name, value and source.</summary>
    public string Fingerprint { get; }

    /// <summary>The default rule set: the document's numbers and the platform's own, each attributed.</summary>
    /// <returns>The rule set every detection uses unless a caller overrides one.</returns>
    public static CupAndHandleRuleSet CreateDefault() => new(
        "cup-and-handle",
        1,
        [
            new(HandleRetracementLow, 0.33m, DocumentSource),
            new(HandleRetracementHigh, 0.50m, DocumentSource),
            new(BreakoutVolumeRatio, 1.40m, DocumentSource),
            new(StopDistanceLow, 0.05m, DocumentSource),
            new(StopDistanceHigh, 0.08m, DocumentSource),
            new(RimSymmetryTolerance, 0.05m, PlatformSource),
            new(MinimumCupDepth, 0.08m, PlatformSource),
            new(MinimumCupSessions, 35m, PlatformSource),
            new(UShapeProximity, 0.15m, PlatformSource),
            new(MinimumUShapeSessions, 5m, PlatformSource),
            new(MinimumPriorUptrend, 0.10m, PlatformSource),
            new(HandleLengthMin, 3m, PlatformSource),
            new(HandleLengthMax, 26m, PlatformSource),
            new(HandleVolumeRatio, 1.00m, PlatformSource),
            new(WindowSessions, 120m, PlatformSource),
            new(MinimumWindowSessions, 40m, PlatformSource),
        ]);

    /// <summary>One tolerance's value.</summary>
    /// <param name="name">The tolerance's name.</param>
    /// <returns>The value, or <c>null</c> when the rule set does not carry it.</returns>
    public decimal? Value(string name) =>
        Tolerances.FirstOrDefault(tolerance => string.Equals(tolerance.Name, name, StringComparison.Ordinal))?.Value;

    /// <summary>
    /// A copy of this rule set with one tolerance overridden — a <b>new</b> rule set, with a new fingerprint, so the answer
    /// that uses it can name what it used.
    /// </summary>
    /// <param name="name">The tolerance to override.</param>
    /// <param name="value">Its new value.</param>
    /// <returns>The overridden rule set.</returns>
    /// <exception cref="ArgumentException">The name is not a tolerance of this rule set.</exception>
    public CupAndHandleRuleSet With(string name, decimal value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (Tolerances.All(tolerance => !string.Equals(tolerance.Name, name, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"'{name}' is not a tolerance of rule set '{Identity}'.", nameof(name));
        }

        var tolerances = Tolerances
            .Select(tolerance => string.Equals(tolerance.Name, name, StringComparison.Ordinal)
                ? tolerance with { Value = value }
                : tolerance)
            .ToArray();

        return new(Identity, Version, tolerances);
    }

    /// <summary>The digest of a rule set's content: identity, version and every tolerance's name, value and source.</summary>
    /// <param name="tolerances">The tolerances.</param>
    /// <returns>Lower-case hexadecimal SHA-256.</returns>
    private static string Digest(string identity, int version, IReadOnlyList<CupAndHandleTolerance> tolerances)
    {
        var builder = new StringBuilder($"{identity}|v={version}|");

        foreach (var tolerance in tolerances.OrderBy(tolerance => tolerance.Name, StringComparer.Ordinal))
        {
            builder.Append(CultureInfo.InvariantCulture, $"{tolerance.Name}={tolerance.Value:0.######}:{tolerance.Source};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }
}

/// <summary>
/// One recorded session as the detector reads it (<c>WAVE-4.9</c>, <c>WI-0258</c>): the date, the high and low the shape is
/// measured from, the close the pivot is cleared by and the volume the breakout is weighed with.
/// </summary>
/// <param name="TradingDate">The session.</param>
/// <param name="High">The session's high.</param>
/// <param name="Low">The session's low.</param>
/// <param name="Close">The session's close.</param>
/// <param name="Volume">The session's volume.</param>
public readonly record struct CupAndHandleBar(
    DateTime TradingDate,
    decimal High,
    decimal Low,
    decimal Close,
    decimal Volume);

/// <summary>
/// The geometry the detector measured (<c>WAVE-4.9</c>, <c>WI-0258</c>): the two rims and where they sit, the bottom, the depth,
/// the cup's length, the U-shape count, the prior uptrend, the handle and the pivot.
/// </summary>
/// <param name="RimLeft">The highest high in the window's first third.</param>
/// <param name="RimLeftSession">The session that high belongs to.</param>
/// <param name="RimRight">The highest high in the window's last third.</param>
/// <param name="RimRightSession">The session that high belongs to.</param>
/// <param name="Bottom">The lowest low between the rims.</param>
/// <param name="BottomSession">The session that low belongs to.</param>
/// <param name="Depth">The mean rim less the bottom.</param>
/// <param name="DepthPercent">The depth as a percentage of the mean rim.</param>
/// <param name="CupSessions">Sessions between the two rims.</param>
/// <param name="UShapeSessions">Sessions inside the U-shape proximity of the bottom.</param>
/// <param name="PriorUptrendPercent">The rise into the left rim, as a percentage.</param>
/// <param name="HandleLow">The lowest low after the right rim, before the pivot, or <c>null</c> when there is no handle.</param>
/// <param name="HandleLowSession">The session that low belongs to, or <c>null</c>.</param>
/// <param name="HandleSessions">Sessions after the right rim up to the pivot, or <c>null</c>.</param>
/// <param name="HandleRetracement">The handle's retracement of the depth, or <c>null</c>.</param>
/// <param name="HandleVolumeRatio">The handle's mean volume over the cup's last third, or <c>null</c>.</param>
/// <param name="Pivot">The right rim's high — the level a close must clear.</param>
/// <param name="PivotCleared">Whether a close cleared it on the rule set's breakout volume.</param>
/// <param name="BreakoutVolumeRatio">The clearing session's volume over the 50-session average, or <c>null</c>.</param>
public sealed record CupAndHandleGeometry(
    decimal RimLeft,
    DateTime RimLeftSession,
    decimal RimRight,
    DateTime RimRightSession,
    decimal Bottom,
    DateTime BottomSession,
    decimal Depth,
    decimal DepthPercent,
    int CupSessions,
    int UShapeSessions,
    decimal PriorUptrendPercent,
    decimal? HandleLow,
    DateTime? HandleLowSession,
    int? HandleSessions,
    decimal? HandleRetracement,
    decimal? HandleVolumeRatio,
    decimal Pivot,
    bool PivotCleared,
    decimal? BreakoutVolumeRatio);

/// <summary>
/// The pattern's own projections (<c>WAVE-4.9</c>, <c>WI-0259</c>): the target the document defines, the stop as a distance, and
/// whether that distance lies inside the document's band.
/// </summary>
/// <param name="Target">Pivot + depth, or <c>null</c> when no geometry exists.</param>
/// <param name="StopDistance">`(pivot − handle low) ÷ pivot`, or <c>null</c> when there is no handle low.</param>
/// <param name="StopInBand">Whether the stop distance lies inside the document's band.</param>
/// <param name="Statement">One sentence saying whose projections these are, and what the band says.</param>
public sealed record CupAndHandleProjections(
    decimal? Target,
    decimal? StopDistance,
    bool StopInBand,
    string Statement);

/// <summary>
/// The detector's answer (<c>WAVE-4.9</c>, <c>WI-0258</c>): the state, the geometry and projections measured, the rule set that
/// measured them, a fingerprint of the bars read, and the first condition that failed when it is not a pattern.
/// </summary>
/// <param name="State">`CupForming`, `HandleForming`, `PivotCleared` or `NotAPattern`.</param>
/// <param name="Geometry">What was measured, or <c>null</c> for a series too short to measure.</param>
/// <param name="Projections">The pattern's target and stop distance, or <c>null</c>.</param>
/// <param name="FailedCondition">The first condition that failed, or <c>null</c>.</param>
/// <param name="RuleSetIdentity">The rule set's identity.</param>
/// <param name="RuleSetVersion">The rule set's version.</param>
/// <param name="RuleSetFingerprint">The rule set's content digest.</param>
/// <param name="Tolerances">Every tolerance the detection used, with its source.</param>
/// <param name="BarsFingerprint">Digest of exactly the bars the detector read.</param>
/// <param name="SessionsRead">How many sessions the detector read.</param>
/// <param name="Note">What a state is, and what it is not.</param>
/// <param name="Absence">Why no detection was possible, or <c>null</c>.</param>
public sealed record CupAndHandleModel(
    string State,
    CupAndHandleGeometry? Geometry,
    CupAndHandleProjections? Projections,
    string? FailedCondition,
    string RuleSetIdentity,
    int RuleSetVersion,
    string RuleSetFingerprint,
    IReadOnlyList<CupAndHandleTolerance> Tolerances,
    string BarsFingerprint,
    int SessionsRead,
    string Note,
    string? Absence)
{
    /// <summary>Whether the detection is a pattern in one of its forming or cleared states.</summary>
    public bool IsPattern => State != CupAndHandleStates.NotAPattern && Absence is null;
}

/// <summary>The four states PIQ 09 §3.5 defines (<c>WAVE-4.9</c>, <c>WI-0258</c>), as the names that travel in the payload.</summary>
public static class CupAndHandleStates
{
    /// <summary>Rims and depth measured; no handle yet.</summary>
    public const string CupForming = "CupForming";

    /// <summary>A handle inside its retracement and volume conditions; the pivot is not cleared.</summary>
    public const string HandleForming = "HandleForming";

    /// <summary>A close cleared the pivot on the rule set's breakout volume.</summary>
    public const string PivotCleared = "PivotCleared";

    /// <summary>The first condition that failed, named.</summary>
    public const string NotAPattern = "NotAPattern";
}

/// <summary>
/// PIQ 09 §3.5's cup-and-handle detector (<c>WAVE-4.9</c>, <c>WI-0258</c>, <c>DEC-187</c>): a state, the geometry measured and the
/// first condition that failed — arithmetic over the bars it is handed and nothing else.
/// </summary>
/// <remarks>
/// <para>
/// <b>It measures; it does not advise.</b> Every quantity is a maximum, a minimum or a ratio over a named window of recorded
/// bars. There is no indicator, no projection the document does not define, and no sentence that says what to do.
/// </para>
/// <para>
/// <b>The first condition that failed is the answer.</b> The conditions are checked in a fixed order — depth, rim symmetry, cup
/// length, U-shape, prior uptrend, handle retracement, handle volume, handle length — so the same series always yields the same
/// sentence, and a reader can fix one condition and see the next.
/// </para>
/// <para>
/// <b>A short series is an absence, not a verdict.</b> Fewer sessions than the rule set's minimum cannot be a shape, and saying
/// `NotAPattern` about them would be a claim the record does not support.
/// </para>
/// </remarks>
public static class CupAndHandleDetector
{
    /// <summary>Sessions the breakout volume is measured against the average of.</summary>
    public const int BreakoutVolumeWindow = 50;

    /// <summary>Decimal places a served ratio or percentage carries.</summary>
    public const int PercentDecimalPlaces = 4;

    /// <summary>What a detection is, and what it is not, stated with every answer.</summary>
    public const string MethodNote =
        "A cup-and-handle state is a measurement over recorded sessions: the two rims, the bottom, the depth, the handle and the " +
        "pivot, with every tolerance named and attributed. It is arithmetic, not a prediction or a recommendation, and it never " +
        "enters or moves a valuation.";

    /// <summary>
    /// Measures the shape over the bars handed to it.
    /// </summary>
    /// <param name="bars">The recorded sessions, oldest first.</param>
    /// <param name="rules">The rule set to measure with.</param>
    /// <returns>The state, the geometry and the first condition that failed.</returns>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static CupAndHandleModel Compute(IReadOnlyList<CupAndHandleBar> bars, CupAndHandleRuleSet rules)
    {
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(rules);

        var window = Math.Max((int)(rules.Value(CupAndHandleRuleSet.WindowSessions) ?? 120m), 3);
        var minimum = (int)(rules.Value(CupAndHandleRuleSet.MinimumWindowSessions) ?? 40m);
        var series = bars.Count > window ? bars.Skip(bars.Count - window).ToArray() : bars.ToArray();

        if (series.Length < minimum)
        {
            return Absent(
                series,
                rules,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The record holds {series.Length} session(s) and the rule set needs at least {minimum} to measure the shape: a window too short to measure is an absence, not a verdict."));
        }

        var third = series.Length / 3;
        var leftEnd = Math.Max(third, 1);
        var rightStart = series.Length - third;

        var leftIndex = IndexOfHighestHigh(series, 0, leftEnd);

        // The right rim is the resistance level, not the breakout: a bar that has already closed above the left rim is the
        // breakout itself, so it cannot also be the level the breakout clears.
        var rightIndex = IndexOfHighestHighBelowClose(series, rightStart, series.Length, series[leftIndex].High);

        if (rightIndex < 0)
        {
            rightIndex = IndexOfHighestHigh(series, rightStart, series.Length);
        }

        if (rightIndex <= leftIndex + 1)
        {
            return NotAPattern(series, rules, "cupLength", "The two rims are not far enough apart to enclose a cup.");
        }

        var rimLeft = series[leftIndex].High;
        var rimRight = series[rightIndex].High;
        var meanRim = (rimLeft + rimRight) / 2m;

        var bottomIndex = IndexOfLowestLow(series, leftIndex + 1, rightIndex);
        var bottom = series[bottomIndex].Low;
        var depth = meanRim - bottom;

        if (meanRim <= 0m || depth <= 0m)
        {
            return NotAPattern(series, rules, "depth", "The measured depth is not positive, so there is no cup to measure.");
        }

        var depthRatio = depth / meanRim;

        if (depthRatio < (rules.Value(CupAndHandleRuleSet.MinimumCupDepth) ?? 0.08m))
        {
            return NotAPattern(
                series,
                rules,
                "depth",
                string.Create(CultureInfo.InvariantCulture, $"The cup is {depthRatio:0.####} of the rim deep, below the rule set's minimum."));
        }

        var symmetry = Math.Abs(rimRight - rimLeft) / rimLeft;

        if (symmetry > (rules.Value(CupAndHandleRuleSet.RimSymmetryTolerance) ?? 0.05m))
        {
            return NotAPattern(
                series,
                rules,
                "rimSymmetry",
                string.Create(CultureInfo.InvariantCulture, $"The rims differ by {symmetry:0.####} of the left rim, more than the rule set allows."));
        }

        var cupSessions = rightIndex - leftIndex;

        if ((decimal)cupSessions < (rules.Value(CupAndHandleRuleSet.MinimumCupSessions) ?? 35m))
        {
            return NotAPattern(
                series,
                rules,
                "cupLength",
                string.Create(CultureInfo.InvariantCulture, $"The cup runs {cupSessions} session(s), fewer than the rule set's minimum."));
        }

        // "Within 15% of the bottom" is read against the cup depth, not the price: the price reading would include almost
        // every session between the rims, and a V-shaped base would pass it.
        var uSessions = CountNearBottom(
            series,
            leftIndex + 1,
            rightIndex,
            bottom + ((rules.Value(CupAndHandleRuleSet.UShapeProximity) ?? 0.15m) * depth));

        if ((decimal)uSessions < (rules.Value(CupAndHandleRuleSet.MinimumUShapeSessions) ?? 5m))
        {
            return NotAPattern(
                series,
                rules,
                "uShape",
                string.Create(CultureInfo.InvariantCulture, $"Only {uSessions} session(s) sit near the bottom: the base is a spike, not a rounded one."));
        }

        var priorLow = series.Take(leftIndex + 1).Min(bar => bar.Low);
        var uptrend = priorLow > 0m ? (rimLeft - priorLow) / priorLow : 0m;

        if (uptrend < (rules.Value(CupAndHandleRuleSet.MinimumPriorUptrend) ?? 0.10m))
        {
            return NotAPattern(
                series,
                rules,
                "priorUptrend",
                string.Create(CultureInfo.InvariantCulture, $"The rise into the left rim is {uptrend:0.####}, below the rule set's minimum."));
        }

        var handleMinimum = (int)(rules.Value(CupAndHandleRuleSet.HandleLengthMin) ?? 3m);
        var handleMaximum = (int)(rules.Value(CupAndHandleRuleSet.HandleLengthMax) ?? 26m);
        var handleStart = rightIndex + 1;

        if (series.Length - handleStart < handleMinimum)
        {
            return Model(
                series,
                rules,
                CupAndHandleStates.CupForming,
                Geometry(series, leftIndex, rightIndex, bottomIndex, rimLeft, rimRight, meanRim, depth, cupSessions, uSessions, uptrend, null, null, null, null, null, false, null),
                Projections(rimLeft, rimRight, bottom, depth, null, rules),
                null,
                null);
        }

        var pivotIndex = FirstCloseAbove(series, handleStart, rimRight);
        var handleEnd = pivotIndex >= 0 ? pivotIndex : series.Length;
        var handleSessions = handleEnd - handleStart;

        if (handleSessions < handleMinimum)
        {
            return Model(
                series,
                rules,
                CupAndHandleStates.CupForming,
                Geometry(series, leftIndex, rightIndex, bottomIndex, rimLeft, rimRight, meanRim, depth, cupSessions, uSessions, uptrend, null, null, handleSessions, null, null, false, null),
                Projections(rimLeft, rimRight, bottom, depth, null, rules),
                null,
                null);
        }

        var handleBars = series.Skip(handleStart).Take(handleSessions).ToArray();
        var handleLowBar = handleBars.OrderBy(bar => bar.Low).First();
        var handleLow = handleLowBar.Low;
        var retracement = (rimRight - handleLow) / depth;

        if (retracement < (rules.Value(CupAndHandleRuleSet.HandleRetracementLow) ?? 0.33m) ||
            retracement > (rules.Value(CupAndHandleRuleSet.HandleRetracementHigh) ?? 0.50m))
        {
            return NotAPattern(
                series,
                rules,
                "handleRetracement",
                string.Create(CultureInfo.InvariantCulture, $"The handle retraces {retracement:0.####} of the depth, outside the document's band."));
        }

        var cupVolumeMean = MeanVolume(
            series,
            Math.Max(leftIndex + 1, rightIndex - Math.Max(rightIndex / 3, 1)),
            rightIndex);
        var handleVolumeMean = MeanVolume(series, handleStart, handleEnd);
        var volumeRatio = cupVolumeMean > 0m ? handleVolumeMean / cupVolumeMean : 1m;

        if (volumeRatio > (rules.Value(CupAndHandleRuleSet.HandleVolumeRatio) ?? 1.00m))
        {
            return NotAPattern(
                series,
                rules,
                "handleVolume",
                string.Create(CultureInfo.InvariantCulture, $"The handle's volume is {volumeRatio:0.####} of the cup's last third, so it is not declining."));
        }

        if (handleSessions > handleMaximum)
        {
            return NotAPattern(
                series,
                rules,
                "handleLength",
                string.Create(CultureInfo.InvariantCulture, $"The handle runs {handleSessions} session(s), longer than the rule set allows."));
        }

        if (pivotIndex < 0)
        {
            return Model(
                series,
                rules,
                CupAndHandleStates.HandleForming,
                Geometry(series, leftIndex, rightIndex, bottomIndex, rimLeft, rimRight, meanRim, depth, cupSessions, uSessions, uptrend, handleLow, handleLowBar.TradingDate, handleSessions, retracement, volumeRatio, false, null),
                Projections(rimLeft, rimRight, bottom, depth, handleLow, rules),
                null,
                null);
        }

        // The pivot is cleared by a close above it — and only by a close the volume confirms.
        var averageVolume = AverageVolumeBefore(series, pivotIndex, BreakoutVolumeWindow);
        var breakoutRatio = averageVolume > 0m ? series[pivotIndex].Volume / averageVolume : 0m;

        if (breakoutRatio < (rules.Value(CupAndHandleRuleSet.BreakoutVolumeRatio) ?? 1.40m))
        {
            return Model(
                series,
                rules,
                CupAndHandleStates.HandleForming,
                Geometry(series, leftIndex, rightIndex, bottomIndex, rimLeft, rimRight, meanRim, depth, cupSessions, uSessions, uptrend, handleLow, handleLowBar.TradingDate, handleSessions, retracement, volumeRatio, false, breakoutRatio),
                Projections(rimLeft, rimRight, bottom, depth, handleLow, rules),
                "breakoutVolume",
                null);
        }

        return Model(
            series,
            rules,
            CupAndHandleStates.PivotCleared,
            Geometry(series, leftIndex, rightIndex, bottomIndex, rimLeft, rimRight, meanRim, depth, cupSessions, uSessions, uptrend, handleLow, handleLowBar.TradingDate, handleSessions, retracement, volumeRatio, true, breakoutRatio),
            Projections(rimLeft, rimRight, bottom, depth, handleLow, rules),
            null,
            null);
    }

    /// <summary>
    /// The pattern's projections (<c>WAVE-4.9</c>, <c>WI-0259</c>): the target is <c>pivot + depth</c> exactly, and the stop is a
    /// distance reported out of band rather than adjusted.
    /// </summary>
    /// <param name="pivot">The pivot level.</param>
    /// <param name="depth">The measured depth.</param>
    /// <param name="handleLow">The handle's low, or <c>null</c>.</param>
    /// <param name="rules">The rule set whose band the stop is checked against.</param>
    /// <returns>The projections and the sentence that labels them.</returns>
    public static CupAndHandleProjections ComputeProjections(decimal pivot, decimal depth, decimal? handleLow, CupAndHandleRuleSet rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var target = Round(pivot + depth, PercentDecimalPlaces);
        var stop = handleLow is { } low && pivot > 0m ? Round((pivot - low) / pivot, PercentDecimalPlaces) : (decimal?)null;

        var lowBand = rules.Value(CupAndHandleRuleSet.StopDistanceLow) ?? 0.05m;
        var highBand = rules.Value(CupAndHandleRuleSet.StopDistanceHigh) ?? 0.08m;
        var inBand = stop is { } distance && distance >= lowBand && distance <= highBand;

        var statement = stop is not { } measured
            ? "The pattern has no handle low yet, so it has no stop distance: the target is pivot + depth and nothing else is projected."
            : inBand
                ? string.Create(CultureInfo.InvariantCulture, $"The pattern's own projections: target {target:0.####} (pivot + depth) and a stop distance of {measured:0.####}, inside the document's 5–8% band. They are the pattern's arithmetic, not a target price and not an instruction.")
                : string.Create(CultureInfo.InvariantCulture, $"The pattern's own projections: target {target:0.####} (pivot + depth) and a stop distance of {measured:0.####}, outside the document's 5–8% band — reported as out of band rather than adjusted. They are the pattern's arithmetic, not a target price and not an instruction.");

        return new(target, stop, inBand, statement);
    }

    private static CupAndHandleProjections Projections(
        decimal rimLeft,
        decimal rimRight,
        decimal bottom,
        decimal depth,
        decimal? handleLow,
        CupAndHandleRuleSet rules) =>
        ComputeProjections(rimRight, depth, handleLow, rules);

    private static CupAndHandleModel Absent(
        IReadOnlyList<CupAndHandleBar> series,
        CupAndHandleRuleSet rules,
        string absence) =>
        new(
            CupAndHandleStates.NotAPattern,
            null,
            null,
            null,
            rules.Identity,
            rules.Version,
            rules.Fingerprint,
            rules.Tolerances,
            Fingerprint(series),
            series.Count,
            MethodNote,
            absence);

    private static CupAndHandleModel NotAPattern(
        IReadOnlyList<CupAndHandleBar> series,
        CupAndHandleRuleSet rules,
        string condition,
        string reason) =>
        Model(series, rules, CupAndHandleStates.NotAPattern, null, null, condition, reason);

    private static CupAndHandleModel Model(
        IReadOnlyList<CupAndHandleBar> series,
        CupAndHandleRuleSet rules,
        string state,
        CupAndHandleGeometry? geometry,
        CupAndHandleProjections? projections,
        string? failedCondition,
        string? absence) =>
        new(
            state,
            geometry,
            projections,
            failedCondition,
            rules.Identity,
            rules.Version,
            rules.Fingerprint,
            rules.Tolerances,
            Fingerprint(series),
            series.Count,
            MethodNote,
            absence);

    private static CupAndHandleGeometry Geometry(
        IReadOnlyList<CupAndHandleBar> series,
        int leftIndex,
        int rightIndex,
        int bottomIndex,
        decimal rimLeft,
        decimal rimRight,
        decimal meanRim,
        decimal depth,
        int cupSessions,
        int uSessions,
        decimal uptrend,
        decimal? handleLow,
        DateTime? handleLowSession,
        int? handleSessions,
        decimal? retracement,
        decimal? volumeRatio,
        bool pivotCleared,
        decimal? breakoutRatio) =>
        new(
            Round(rimLeft, PercentDecimalPlaces),
            series[leftIndex].TradingDate,
            Round(rimRight, PercentDecimalPlaces),
            series[rightIndex].TradingDate,
            Round(series[bottomIndex].Low, PercentDecimalPlaces),
            series[bottomIndex].TradingDate,
            Round(depth, PercentDecimalPlaces),
            Round(depth / meanRim, PercentDecimalPlaces),
            cupSessions,
            uSessions,
            Round(uptrend, PercentDecimalPlaces),
            handleLow is { } low ? Round(low, PercentDecimalPlaces) : null,
            handleLowSession,
            handleSessions,
            retracement is { } value ? Round(value, PercentDecimalPlaces) : null,
            volumeRatio is { } ratio ? Round(ratio, PercentDecimalPlaces) : null,
            Round(rimRight, PercentDecimalPlaces),
            pivotCleared,
            breakoutRatio is { } breakout ? Round(breakout, PercentDecimalPlaces) : null);

    private static int IndexOfHighestHigh(IReadOnlyList<CupAndHandleBar> series, int start, int end)
    {
        var index = start;

        for (var position = start + 1; position < end; position++)
        {
            if (series[position].High > series[index].High)
            {
                index = position;
            }
        }

        return index;
    }

    private static int IndexOfHighestHighBelowClose(IReadOnlyList<CupAndHandleBar> series, int start, int end, decimal ceiling)
    {
        var index = -1;

        for (var position = start; position < end; position++)
        {
            if (series[position].Close > ceiling)
            {
                continue;
            }

            if (index < 0 || series[position].High > series[index].High)
            {
                index = position;
            }
        }

        return index;
    }

    private static int IndexOfLowestLow(IReadOnlyList<CupAndHandleBar> series, int start, int end)
    {
        var index = start;

        for (var position = start + 1; position < end; position++)
        {
            if (series[position].Low < series[index].Low)
            {
                index = position;
            }
        }

        return index;
    }

    private static int CountNearBottom(IReadOnlyList<CupAndHandleBar> series, int start, int end, decimal ceiling)
    {
        var count = 0;

        for (var position = start; position < end; position++)
        {
            if (series[position].Low <= ceiling)
            {
                count++;
            }
        }

        return count;
    }

    private static int FirstCloseAbove(IReadOnlyList<CupAndHandleBar> series, int start, decimal level)
    {
        for (var position = start; position < series.Count; position++)
        {
            if (series[position].Close > level)
            {
                return position;
            }
        }

        return -1;
    }

    private static decimal MeanVolume(IReadOnlyList<CupAndHandleBar> series, int start, int end)
    {
        if (end <= start)
        {
            return 0m;
        }

        var total = 0m;

        for (var position = start; position < end; position++)
        {
            total += series[position].Volume;
        }

        return total / (end - start);
    }

    private static decimal AverageVolumeBefore(IReadOnlyList<CupAndHandleBar> series, int index, int window)
    {
        var start = Math.Max(0, index - window);
        return MeanVolume(series, start, index);
    }

    /// <summary>Digest of exactly the sessions the detector read, so a detection names its evidence.</summary>
    /// <param name="series">The bars read.</param>
    /// <returns>Lower-case hexadecimal SHA-256.</returns>
    private static string Fingerprint(IReadOnlyList<CupAndHandleBar> series)
    {
        var builder = new StringBuilder("cup-and-handle-bars-v1|");

        foreach (var bar in series)
        {
            builder.Append(CultureInfo.InvariantCulture,
                $"{bar.TradingDate:yyyy-MM-dd}={bar.High:0.####}/{bar.Low:0.####}/{bar.Close:0.####}/{bar.Volume:0.####};");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString())));
    }

    private static decimal Round(decimal value, int decimalPlaces) =>
        Math.Round(value, decimalPlaces, MidpointRounding.AwayFromZero);
}
