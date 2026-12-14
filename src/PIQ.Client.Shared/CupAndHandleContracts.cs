namespace PIQ.Client.Shared;

/// <summary>
/// One tolerance of the cup-and-handle rule set as the client binds it (<c>WAVE-4.10</c>): its value and its source.
/// </summary>
/// <param name="Name">The tolerance's name.</param>
/// <param name="Value">Its value.</param>
/// <param name="Source"><c>document</c> or <c>platform</c>.</param>
public sealed record CupAndHandleTolerance(string Name, decimal Value, string Source);

/// <summary>
/// The geometry the detector measured, as the client binds it (<c>WAVE-4.10</c>): the rims, the bottom, the depth, the handle
/// and the pivot. It is the served measurement; the client draws it and computes nothing.
/// </summary>
/// <param name="RimLeft">The highest high in the first third.</param>
/// <param name="RimLeftSession">The session that high belongs to.</param>
/// <param name="RimRight">The highest high in the last third.</param>
/// <param name="RimRightSession">The session that high belongs to.</param>
/// <param name="Bottom">The lowest low between the rims.</param>
/// <param name="BottomSession">The session that low belongs to.</param>
/// <param name="Depth">The mean rim less the bottom.</param>
/// <param name="DepthPercent">The depth as a share of the mean rim.</param>
/// <param name="CupSessions">Sessions between the rims.</param>
/// <param name="UShapeSessions">Sessions inside the U-shape proximity of the bottom.</param>
/// <param name="PriorUptrendPercent">The rise into the left rim.</param>
/// <param name="HandleLow">The handle's low, or <c>null</c>.</param>
/// <param name="HandleLowSession">The session that low belongs to, or <c>null</c>.</param>
/// <param name="HandleSessions">Sessions in the handle, or <c>null</c>.</param>
/// <param name="HandleRetracement">The handle's retracement of the depth, or <c>null</c>.</param>
/// <param name="HandleVolumeRatio">The handle's volume over the cup's last third, or <c>null</c>.</param>
/// <param name="Pivot">The level a close must clear.</param>
/// <param name="PivotCleared">Whether a close cleared it on the breakout volume.</param>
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

/// <summary>The pattern's own projections as the client binds them (<c>WAVE-4.10</c>).</summary>
/// <param name="Target">Pivot + depth, or <c>null</c>.</param>
/// <param name="StopDistance">`(pivot − handle low) ÷ pivot`, or <c>null</c>.</param>
/// <param name="StopInBand">Whether the distance lies inside the document's band.</param>
/// <param name="Statement">The sentence that labels them.</param>
public sealed record CupAndHandleProjections(
    decimal? Target,
    decimal? StopDistance,
    bool StopInBand,
    string Statement);

/// <summary>
/// The detector's answer as the client binds it (<c>WAVE-4.10</c>): the state, the geometry, the projections, the rule set and
/// the fingerprint of the bars read — or the named absence.
/// </summary>
/// <param name="State">`CupForming`, `HandleForming`, `PivotCleared` or `NotAPattern`.</param>
/// <param name="Geometry">What was measured, or <c>null</c>.</param>
/// <param name="Projections">The pattern's projections, or <c>null</c>.</param>
/// <param name="FailedCondition">The first condition that failed, or <c>null</c>.</param>
/// <param name="RuleSetIdentity">The rule set's identity.</param>
/// <param name="RuleSetVersion">The rule set's version.</param>
/// <param name="RuleSetFingerprint">The rule set's content digest.</param>
/// <param name="Tolerances">Every tolerance the detection used.</param>
/// <param name="BarsFingerprint">Digest of the bars the detector read.</param>
/// <param name="SessionsRead">How many sessions it read.</param>
/// <param name="Note">What a state is, and what it is not.</param>
/// <param name="Absence">Why no detection was possible, or <c>null</c>.</param>
public sealed record CupAndHandleDetection(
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
    public bool IsPattern => State != "NotAPattern" && Absence is null;
}

/// <summary>The cup-and-handle read as the client binds it (<c>WAVE-4.10</c>).</summary>
/// <param name="OpportunityId">The opportunity read.</param>
/// <param name="Symbol">Ticker the opportunity is filed under.</param>
/// <param name="Detection">The detection.</param>
/// <param name="Note">What a detection is, and what it is not.</param>
public sealed record CupAndHandleRead(
    Guid OpportunityId,
    string Symbol,
    CupAndHandleDetection Detection,
    string Note);
