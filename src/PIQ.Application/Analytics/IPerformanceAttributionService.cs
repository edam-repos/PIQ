namespace PIQ.Application.Analytics;

/// <summary>
/// Total return attribution for one opportunity (WI-0027): decomposes the recorded return into capital gain, option
/// premium and dividends, and records the decomposition against the measurement date.
/// </summary>
public interface IPerformanceAttributionService
{
    /// <summary>Reads the recorded attribution history of an opportunity.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="take">Maximum rows to return.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The state, or <c>null</c> when the opportunity does not exist.</returns>
    Task<PerformanceAttributionStateModel?> GetStateAsync(
        Guid opportunityId,
        int take = 10,
        CancellationToken cancellationToken = default);

    /// <summary>Computes the attribution and records it against the latest recorded session.</summary>
    /// <param name="opportunityId">Canonical opportunity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recorded attribution, or the reason nothing was recorded.</returns>
    Task<PerformanceAttributionOperationResult> AttributeAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default);
}
