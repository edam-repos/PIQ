using System.Text.Json;

namespace PIQ.Application.Search;

/// <summary>
/// One stored event-metadata row as the API reports it (WI-0080): the identity and classification the query filtered
/// on, and the semi-structured payload exactly as it was written to PostgreSQL <c>jsonb</c>.
/// </summary>
/// <param name="Id">Event identity, derived from the ingestion fingerprint.</param>
/// <param name="OpportunityId">Canonical opportunity the event belongs to, when known.</param>
/// <param name="EventType">Recorded event class (for example <c>CorporateEvent</c>).</param>
/// <param name="EventTimestamp">Instant the event occurred (UTC).</param>
/// <param name="Source">Provider or subsystem that raised the event.</param>
/// <param name="Payload">
/// The stored payload as JSON. It is schema-less by design, so it travels as an element rather than as a model the
/// platform would have to keep in step with every provider.
/// </param>
/// <param name="PayloadParsed">
/// Whether the stored text was a valid JSON document. When it was not, <paramref name="Payload"/> carries the raw text
/// as a JSON string instead of an object, and the row says so rather than pretending it understood it.
/// </param>
/// <param name="CreatedAt">Instant the row was written (UTC), when the store recorded one.</param>
public sealed record EventMetadataModel(
    Guid Id,
    Guid? OpportunityId,
    string EventType,
    DateTime EventTimestamp,
    string Source,
    JsonElement Payload,
    bool PayloadParsed,
    DateTime? CreatedAt);
