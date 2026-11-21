namespace PIQ.Application.Search;

/// <summary>
/// Read contract for the semi-structured event metadata the ingestion writes into PostgreSQL <c>jsonb</c> (WI-0080).
/// The rows existed before this contract and were reachable only in process; this is the surface a client reads them
/// through.
/// </summary>
public interface IEventMetadataQueryService
{
    /// <summary>
    /// Reads event metadata, newest first, filtered by the three things the store can answer without loading rows:
    /// the opportunity it belongs to, its recorded class, and a JSON containment filter that the GIN index serves.
    /// </summary>
    /// <param name="opportunityId">Optional canonical opportunity identifier.</param>
    /// <param name="eventType">Optional recorded event class.</param>
    /// <param name="contains">
    /// Optional JSON object the payload must contain, for example <c>{"eventClass":"IndustryEvent"}</c>. Blank or
    /// absent matches every row.
    /// </param>
    /// <param name="take">Maximum rows to return; the store clamps it to its own ceiling.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching rows.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="contains"/> is not a JSON object, which no stored payload could ever contain.
    /// </exception>
    Task<IReadOnlyList<EventMetadataModel>> GetAsync(
        Guid? opportunityId,
        string? eventType,
        string? contains,
        int take = 100,
        CancellationToken cancellationToken = default);
}
