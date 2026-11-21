using PIQ.Domain.Models;

namespace PIQ.Domain.Analytics;

/// <summary>
/// One expectation the platform has on file, with the identifier a caller needs to address it (WI-0089).
/// </summary>
/// <remarks>
/// The record itself carries no key: the table's key is a shadow property the aggregate does not expose, because an
/// expectation is owned by an opportunity rather than addressed by the domain. Recording an outcome needs a handle on
/// one row, so the handle travels beside the record instead of leaking a persistence detail into the model.
/// </remarks>
/// <param name="ExpectationId">Identifier of the recorded row.</param>
/// <param name="Record">The recorded expectation.</param>
public sealed record RecordedExpectation(Guid ExpectationId, ExpectationRecord Record);
