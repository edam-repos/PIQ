using PIQ.Domain.Analytics;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Models;

namespace PIQ.Application.Analytics;

/// <summary>
/// Default <see cref="IExpectationService"/> (WI-0081). It reads the opportunity's recorded expectations, lets
/// <see cref="ExpectationSubmissionRules"/> decide whether the submission is valid and whether it repeats something
/// already unresolved, and stages exactly one row when it does not.
/// </summary>
/// <remarks>
/// The read and the write are one unit of work by construction: the duplicate question is answered from the same
/// snapshot the decision was taken on, and the commit follows immediately. The rules live in the domain because the
/// duplicate rule is a fact about the expectation record, not about the API that submitted it.
/// </remarks>
public sealed class ExpectationService : IExpectationService
{
    private readonly IExpectationGovernanceRepository _expectations;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the service.</summary>
    /// <param name="expectations">Reads the recorded expectations and stages the new row.</param>
    /// <param name="timeProvider">Clock for the recorded instant.</param>
    public ExpectationService(IExpectationGovernanceRepository expectations, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(expectations);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _expectations = expectations;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<ExpectationSubmissionResult> SubmitAsync(
        Guid opportunityId,
        ExpectationSubmissionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var expectationType = ExpectationSubmissionRules.NormalizeType(request.ExpectationType);

        if (ExpectationSubmissionRules.ValidateType(expectationType) is { } reason)
        {
            return new ExpectationSubmissionResult(ExpectationSubmissionOutcome.Invalid, null, reason);
        }

        // The snapshot answers two questions at once: does the opportunity exist, and does an unresolved row already
        // hold this expectation. Reading them separately would let the second answer go stale between the two.
        var snapshot = await _expectations
            .ReadAsync(opportunityId, cancellationToken)
            .ConfigureAwait(false);

        if (snapshot is null)
        {
            return new ExpectationSubmissionResult(
                ExpectationSubmissionOutcome.NotFound,
                null,
                "No opportunity is recorded with that identifier.");
        }

        var repeated = ExpectationSubmissionRules.FindRepeatedUnresolved(
            snapshot.Expectations.Select(recorded => recorded.Record),
            expectationType,
            request.ExpectedValue);

        if (repeated is not null)
        {
            var existing = snapshot.Expectations.First(recorded =>
                ReferenceEquals(recorded.Record, repeated) || recorded.Record == repeated);

            return new ExpectationSubmissionResult(
                ExpectationSubmissionOutcome.AlreadyRecorded,
                ToModel(existing),
                "That expectation is already recorded and has no outcome yet, so it was not recorded twice.");
        }

        var record = ExpectationSubmissionRules.CreateRecord(
            expectationType,
            request.ExpectedValue,
            _timeProvider.GetUtcNow().UtcDateTime);

        var expectationId = await _expectations
            .AddExpectationAsync(opportunityId, record, cancellationToken)
            .ConfigureAwait(false);

        await _expectations.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ExpectationSubmissionResult(
            ExpectationSubmissionOutcome.Recorded,
            ToModel(new RecordedExpectation(expectationId, record)),
            null);
    }

    /// <inheritdoc />
    public async Task<ExpectationOutcomeResult> RecordOutcomeAsync(
        Guid opportunityId,
        Guid expectationId,
        ExpectationOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var recorded = await _expectations
            .FindExpectationForUpdateAsync(opportunityId, expectationId, cancellationToken)
            .ConfigureAwait(false);

        if (recorded is null)
        {
            return new ExpectationOutcomeResult(
                ExpectationOutcomeDecision.NotFound,
                null,
                "No expectation with that identifier is recorded against this opportunity.");
        }

        var record = recorded.Record;

        if (ExpectationGovernanceCalculator.IsResolved(record))
        {
            // A recorded outcome is history. Re-sending the same number is a retry and is answered with the row;
            // sending a different one would silently replace what happened, which this platform cannot yet audit.
            return record.ActualValue == request.ActualValue
                ? new ExpectationOutcomeResult(
                    ExpectationOutcomeDecision.AlreadyRecorded,
                    ToModel(recorded),
                    "That outcome is already recorded on this expectation, so nothing was written.")
                : new ExpectationOutcomeResult(
                    ExpectationOutcomeDecision.AlreadyResolved,
                    ToModel(recorded),
                    "This expectation already carries a different outcome. Overwriting it would lose what was recorded, and the platform has no correction trail to write the replacement into.");
        }

        ExpectationSubmissionRules.ApplyOutcome(record, request.ActualValue);

        await _expectations.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return new ExpectationOutcomeResult(ExpectationOutcomeDecision.Recorded, ToModel(recorded), null);
    }
    private static ExpectationFactModel ToModel(RecordedExpectation recorded)
    {
        ArgumentNullException.ThrowIfNull(recorded);

        var record = recorded.Record;

        return new ExpectationFactModel(
            recorded.ExpectationId,
            record.CreatedDate,
            record.ExpectationType,
            record.ExpectedValue,
            record.ActualValue,
            record.Variance,
            record.Status);
    }
}
