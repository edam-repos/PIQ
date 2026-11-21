using System.Text.Json;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Search;

namespace PIQ.Application.Search;

/// <summary>
/// Default <see cref="IEventMetadataQueryService"/> (WI-0080). It translates one request into an
/// <see cref="EventMetadataQuery"/> and projects the stored rows onto the read model; the containment predicate and
/// the ordering stay in the PostgreSQL repository, where the GIN index can serve them.
/// </summary>
public sealed class EventMetadataQueryService : IEventMetadataQueryService
{
    private readonly IEventMetadataRepository _metadata;

    /// <summary>Creates the service.</summary>
    /// <param name="metadata">Store of the ingested event payloads.</param>
    public EventMetadataQueryService(IEventMetadataRepository metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        _metadata = metadata;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EventMetadataModel>> GetAsync(
        Guid? opportunityId,
        string? eventType,
        string? contains,
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        var containment = NormalizeContainment(contains);

        var entries = await _metadata
            .FindAsync(
                new EventMetadataQuery(
                    PayloadContainsJson: containment,
                    EventType: string.IsNullOrWhiteSpace(eventType) ? null : eventType.Trim(),
                    OpportunityId: opportunityId,
                    Limit: take),
                cancellationToken)
            .ConfigureAwait(false);

        return entries.Select(ToModel).ToArray();
    }

    /// <summary>
    /// Validates the containment filter before it reaches SQL. A string that is not a JSON object would either throw
    /// inside PostgreSQL or, worse, match nothing for a reason the caller could not see; answering "that is not a
    /// filter the store can serve" is the honest response. A blank filter means "no containment constraint" and is
    /// passed as an empty object, which every stored object contains.
    /// </summary>
    private static string NormalizeContainment(string? contains)
    {
        if (string.IsNullOrWhiteSpace(contains))
        {
            return "{}";
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(contains);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException(
                "The containment filter must be a JSON object, for example {\"eventClass\":\"IndustryEvent\"}.",
                nameof(contains),
                exception);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException(
                    "The containment filter must be a JSON object, for example {\"eventClass\":\"IndustryEvent\"}.",
                    nameof(contains));
            }

            return document.RootElement.GetRawText();
        }
    }

    private static EventMetadataModel ToModel(EventMetadataEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // A stored payload that is not valid JSON is a fact about the row, not a reason to fail the whole list: the
        // raw text travels as a JSON string and PayloadParsed says which of the two the caller is looking at.
        try
        {
            using var document = JsonDocument.Parse(entry.PayloadJson);

            return new EventMetadataModel(
                entry.Id,
                entry.OpportunityId,
                entry.EventType,
                entry.EventTimestamp,
                entry.Source,
                document.RootElement.Clone(),
                PayloadParsed: true,
                entry.CreatedAt);
        }
        catch (JsonException)
        {
            return new EventMetadataModel(
                entry.Id,
                entry.OpportunityId,
                entry.EventType,
                entry.EventTimestamp,
                entry.Source,
                JsonSerializer.SerializeToElement(entry.PayloadJson),
                PayloadParsed: false,
                entry.CreatedAt);
        }
    }
}
