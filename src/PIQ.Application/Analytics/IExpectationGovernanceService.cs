using PIQ.Domain.Analytics;

namespace PIQ.Application.Analytics;

/// <summary>
/// Expectation governance and scenario analysis for one opportunity (WI-0026): reads the recorded expectations,
/// derives the scenarios they imply, and records the assessment that explains them. The arithmetic is
/// <see cref="ExpectationGovernanceCalculator"/>'s; this surface only reads, maps and persists.
/// </summary>
public interface IExpectationGovernanceService
{
    /// <summary>Reads the recorded expectations, the stored scores and the most recent assessment.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ExpectationGovernanceStateModel?> GetStateAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Derives the scenarios from the recorded expectations without persisting anything.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The live analysis, or <c>null</c> when the opportunity does not exist.</returns>
    Task<ExpectationScenarioModel?> PreviewAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);

    /// <summary>Derives the scenarios and records the assessment with its evidence fingerprint.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded assessment, or a not-found outcome.</returns>
    Task<ExpectationAssessmentResult> AssessAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
