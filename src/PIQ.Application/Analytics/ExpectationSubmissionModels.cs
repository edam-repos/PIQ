namespace PIQ.Application.Analytics;

/// <summary>
/// What a caller submits to record an expectation (WI-0081): the measure and the value. Everything else the row
/// carries — the recorded instant, the empty outcome and the status — is the platform's to decide, not the caller's.
/// </summary>
/// <param name="ExpectationType">Measure the expectation is about, for example <c>Revenue</c> or <c>PriceTarget</c>.</param>
/// <param name="ExpectedValue">Value expected for that measure.</param>
public sealed record ExpectationSubmissionRequest(string ExpectationType, decimal ExpectedValue);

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
