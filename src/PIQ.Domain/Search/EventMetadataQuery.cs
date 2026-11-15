namespace PIQ.Domain.Search;

/// <summary>Parameters for querying semi-structured event metadata.</summary>
/// <param name="PayloadContainsJson">
/// JSON object that the stored payload must contain, for example <c>{"severity":"high"}</c>. Uses JSONB
/// containment (<c>@&gt;</c>) so the GIN index applies.
/// </param>
/// <param name="EventType">Optional restriction to one event classification.</param>
/// <param name="OpportunityId">Optional restriction to one canonical opportunity.</param>
/// <param name="Limit">Maximum number of rows to return (1–500).</param>
public sealed record EventMetadataQuery(
    string PayloadContainsJson,
    string? EventType = null,
    Guid? OpportunityId = null,
    int Limit = 100);
