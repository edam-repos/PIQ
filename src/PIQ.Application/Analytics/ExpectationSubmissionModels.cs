namespace PIQ.Application.Analytics;

/// <summary>
/// What a caller submits to record an expectation (WI-0081): the measure and the value. Everything else the row
/// carries — the recorded instant, the empty outcome and the status — is the platform's to decide, not the caller's.
/// </summary>
/// <param name="ExpectationType">Measure the expectation is about, for example <c>Revenue</c> or <c>PriceTarget</c>.</param>
/// <param name="ExpectedValue">Value expected for that measure.</param>
public sealed record ExpectationSubmissionRequest(string ExpectationType, decimal ExpectedValue);

/// <summary>
/// What a caller submits to record what actually happened to a recorded expectation (WI-0089). Only the realised value
/// is the caller's: the variance and the status follow from it and the expectation it resolves.
/// </summary>
/// <param name="ActualValue">Value that was actually realised.</param>
public sealed record ExpectationOutcomeRequest(decimal ActualValue);

/// <summary>What happened when an outcome was recorded against an expectation.</summary>
public enum ExpectationOutcomeDecision
{
    /// <summary>The outcome was recorded: the row now carries the realised value, its variance and a resolved status.</summary>
    Recorded,

    /// <summary>The row already carried exactly this outcome, so nothing was written.</summary>
    AlreadyRecorded,

    /// <summary>
    /// The row already carried a different outcome. A recorded outcome is history, so it is refused rather than
    /// overwritten: the platform has no correction trail to write the replacement into.
    /// </summary>
    AlreadyResolved,

    /// <summary>No expectation with that identifier is recorded against the opportunity.</summary>
    NotFound,
}

/// <summary>Result of recording an outcome.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Expectation">The resolved expectation, when one was found.</param>
/// <param name="Reason">Why the outcome was refused, when it was.</param>
public sealed record ExpectationOutcomeResult(
    ExpectationOutcomeDecision Outcome,
    ExpectationFactModel? Expectation,
    string? Reason);

/// <summary>What happened when an expectation was submitted.</summary>
public enum ExpectationSubmissionOutcome
{
    /// <summary>The expectation was recorded as a new row.</summary>
    Recorded,

    /// <summary>
    /// The submission repeated an unresolved expectation already on file, so that row is the answer and no second row
    /// was written: a duplicate would move the anchor the governance analysis derives from the mean.
    /// </summary>
    AlreadyRecorded,

    /// <summary>The submission could not be recorded as it stood.</summary>
    Invalid,

    /// <summary>No opportunity exists with that identifier.</summary>
    NotFound,
}

/// <summary>Result of recording an expectation.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Expectation">The recorded row, or the row the submission repeated.</param>
/// <param name="Reason">Why the submission was refused, when it was.</param>
public sealed record ExpectationSubmissionResult(
    ExpectationSubmissionOutcome Outcome,
    ExpectationFactModel? Expectation,
    string? Reason);
