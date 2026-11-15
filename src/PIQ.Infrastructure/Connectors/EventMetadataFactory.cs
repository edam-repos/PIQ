using System.Text.Json;
using PIQ.Domain.Models;
using PIQ.Domain.Search;
using PIQ.Domain.Security;

namespace PIQ.Infrastructure.Connectors;

/// <summary>
/// Projects an ingested event onto the semi-structured PostgreSQL <c>jsonb</c> metadata store (PIQ 02,
/// docs/project-specifications.md §4.2). The projection carries the same evidence the canonical write does —
/// the ingestion fingerprint of the fact that produced it — so the two sinks can be reconciled row by row and a
/// re-delivery lands on the row it already wrote instead of appending a second one (DEC-026, DEC-033).
/// </summary>
internal static class EventMetadataFactory
{
    /// <summary>
    /// Namespace of the deterministic identity. It is part of the hash input, not decoration: an event whose
    /// ingestion fingerprint happens to equal another entity's fingerprint must still get its own row.
    /// </summary>
    private const string IdentityScope = "event-metadata";

    // camelCase keeps the stored object readable in psql and stable for jsonb containment queries; the options
    // instance is shared because building one per event is measurable work for no benefit.
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Projects a company-level event (filing notice, guidance change, corporate action).</summary>
    /// <param name="corporateEvent">Event the canonical write recorded.</param>
    /// <param name="context">Evidence identity shared by the canonical row and this entry.</param>
    /// <returns>The metadata entry to upsert, with the impacts the canonical row carries.</returns>
    internal static EventMetadataEntry FromCorporateEvent(
        CorporateEvent corporateEvent,
        EventMetadataContext context)
    {
        ArgumentNullException.ThrowIfNull(corporateEvent);

        return Create(
            context,
            eventClass: nameof(CorporateEvent),
            classification: corporateEvent.EventType,
            eventDate: corporateEvent.EventDate,
            title: corporateEvent.Title,
            summary: corporateEvent.Summary,
            impactClassification: corporateEvent.ImpactClassification,
            impacts: new EventImpactPayload(
                corporateEvent.ConfidenceImpact,
                corporateEvent.RiskImpact,
                corporateEvent.ExpectationImpact));
    }

    /// <summary>
    /// Projects an industry or macroeconomic event. <see cref="IndustryEvent"/> records no numeric impact, so the
    /// impact block is written with nulls rather than zeroes: a measured zero impact and an unmeasured one are
    /// different facts, and only one of them is true here.
    /// </summary>
    /// <param name="industryEvent">Event the canonical write recorded.</param>
    /// <param name="context">Evidence identity shared by the canonical row and this entry.</param>
    /// <returns>The metadata entry to upsert.</returns>
    internal static EventMetadataEntry FromIndustryEvent(
        IndustryEvent industryEvent,
        EventMetadataContext context)
    {
        ArgumentNullException.ThrowIfNull(industryEvent);

        return Create(
            context,
            eventClass: nameof(IndustryEvent),
            classification: industryEvent.EventType,
            eventDate: industryEvent.EventDate,
            title: industryEvent.Title,
            summary: industryEvent.Summary,
            impactClassification: industryEvent.ImpactClassification,
            impacts: EventImpactPayload.Unmeasured);
    }

    /// <summary>
    /// Derives the entry identity from the ingestion fingerprint, so re-ingesting a payload targets the row it
    /// already wrote. The fingerprint is the same SHA-256 digest the canonical write records in
    /// <c>ConnectorIngestionRecord.Fingerprint</c> (<see cref="PIQ.Domain.Normalization.CanonicalFingerprint"/>);
    /// hashing it again through <see cref="DeterministicGuid"/> only maps it onto the store's key space, so the
    /// identity is stable across processes, machines and restarts.
    /// </summary>
    /// <param name="fingerprint">Fingerprint of the fact that produced the event.</param>
    /// <returns>The metadata row identity.</returns>
    internal static Guid CreateId(string fingerprint) =>
        DeterministicGuid.Create($"{IdentityScope}|{fingerprint}");

    private static EventMetadataEntry Create(
        EventMetadataContext context,
        string eventClass,
        string classification,
        DateTime eventDate,
        string title,
        string summary,
        string impactClassification,
        EventImpactPayload impacts)
    {
        ArgumentNullException.ThrowIfNull(context);

        var payload = new EventMetadataPayload(
            eventClass,
            classification,
            title,
            summary,
            impactClassification,
            impacts,
            DateOnly.FromDateTime(eventDate),
            context.Symbol,
            context.OpportunityId,
            context.NaturalKey,
            context.Fingerprint,
            context.ProviderId,
            context.Dataset);

        return new EventMetadataEntry
        {
            Id = CreateId(context.Fingerprint),
            OpportunityId = context.OpportunityId == Guid.Empty ? null : context.OpportunityId,
            EventType = eventClass,
            EventTimestamp = AsUtc(eventDate),
            Source = context.ProviderId,
            PayloadJson = JsonSerializer.Serialize(payload, SerializerOptions),
        };
    }

    /// <summary>
    /// Npgsql maps <c>timestamptz</c> to a UTC <see cref="DateTime"/> and rejects an unspecified one, so a reader
    /// that left the kind unset (a hand-built event, a payload without an offset) is interpreted as UTC — which is
    /// what every normalizer in this layer already means by an event date.
    /// </summary>
    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    /// <summary>
    /// Evidence identity of one canonical event: what the canonical row recorded, so a reader of the metadata
    /// store can join back to SQL Server. Not a payload shape — the persisted JSON is
    /// <see cref="EventMetadataPayload"/>.
    /// </summary>
    /// <param name="OpportunityId">Canonical opportunity the event belongs to.</param>
    /// <param name="ProviderId">Provider whose payload produced the event.</param>
    /// <param name="Dataset">Provider dataset the event was read from.</param>
    /// <param name="Symbol">Symbol or series identifier the payload was filed under.</param>
    /// <param name="NaturalKey">Natural key of the canonical row, unique within its entity type.</param>
    /// <param name="Fingerprint">Ingestion fingerprint that identifies the evidence and this row.</param>
    internal sealed record EventMetadataContext(
        Guid OpportunityId,
        string ProviderId,
        string Dataset,
        string? Symbol,
        string NaturalKey,
        string Fingerprint);

    /// <summary>
    /// The stored <c>jsonb</c> object. Key names are part of the read contract for any consumer querying the
    /// metadata store, so they are declared here rather than assembled inline.
    /// </summary>
    /// <param name="EventClass">Canonical entity class: <c>CorporateEvent</c> or <c>IndustryEvent</c>.</param>
    /// <param name="EventType">Event classification, for example <c>Filing</c> or <c>Macroeconomic</c>.</param>
    /// <param name="Title">Event headline.</param>
    /// <param name="Summary">Event narrative.</param>
    /// <param name="ImpactClassification">Impact classification recorded on the canonical row.</param>
    /// <param name="Impacts">Measured impacts; unmeasured dimensions are null.</param>
    /// <param name="EventDate">Date the event occurred, ISO 8601.</param>
    /// <param name="Symbol">Symbol or series identifier the event was filed under.</param>
    /// <param name="OpportunityId">Canonical opportunity, for the join back to SQL Server.</param>
    /// <param name="NaturalKey">Natural key of the canonical row.</param>
    /// <param name="Fingerprint">Ingestion fingerprint, equal to the one on the ingestion record.</param>
    /// <param name="ProviderId">Provider that supplied the event.</param>
    /// <param name="Dataset">Provider dataset the event was read from.</param>
    private sealed record EventMetadataPayload(
        string EventClass,
        string EventType,
        string Title,
        string Summary,
        string ImpactClassification,
        EventImpactPayload Impacts,
        DateOnly EventDate,
        string? Symbol,
        Guid OpportunityId,
        string NaturalKey,
        string Fingerprint,
        string ProviderId,
        string Dataset);

    /// <summary>
    /// The three measured impacts an event may carry (PIQ 05 Domain 12). Nullable because
    /// <see cref="IndustryEvent"/> does not model them: the metadata store records "not measured" instead of
    /// inventing a zero impact.
    /// </summary>
    /// <param name="Confidence">Impact on the opportunity confidence score.</param>
    /// <param name="Risk">Impact on the opportunity risk score.</param>
    /// <param name="Expectation">Impact on the recorded expectations.</param>
    private sealed record EventImpactPayload(decimal? Confidence, decimal? Risk, decimal? Expectation)
    {
        /// <summary>An impact block for a class that records no numeric impact.</summary>
        internal static EventImpactPayload Unmeasured { get; } = new(null, null, null);
    }
}
