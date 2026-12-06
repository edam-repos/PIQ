using PIQ.Domain.Connectors;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The data-source surface (<c>WAVE-3.27</c> refinement, <c>WI-0209</c>): which connectors this host can actually use, so a
/// reader who sees a kind of fact missing can read whether the source is configured rather than guess. It exposes provider
/// ids, categories and a configured flag — no key, no credential and no endpoint secret.
/// </summary>
public static class ConnectorEndpoints
{
    /// <summary>Maps <c>/api/connectors</c>.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqConnectorEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/connectors", (IConnectorProviderRegistry registry) =>
            {
                var sources = registry.Availability
                    .Select(availability => new ConnectorAvailabilityModel(
                        availability.ProviderId,
                        availability.DisplayName,
                        availability.Categories.Select(category => category.ToString()).ToArray(),
                        availability.IsConfigured,
                        availability.Feed))
                    .ToArray();

                return Results.Ok(sources);
            })
            .RequireAuthorization(PiqCapabilities.OpportunityRead)
            .WithName("ListConnectorAvailability")
            .WithSummary(
                "Lists the data sources this host can use, with the categories each serves and whether its configuration is " +
                "present. A source that is not configured is why a kind of fact is missing. Requires the Opportunity.Read " +
                "capability; no credential is exposed.");

        return app;
    }
}

/// <summary>One data source as the client reads it (<c>WI-0209</c>): who it is, what it serves and whether it is configured.</summary>
/// <param name="ProviderId">Provider identifier, for example <c>sec-edgar</c>.</param>
/// <param name="DisplayName">Name a reader recognises.</param>
/// <param name="Categories">Data categories the provider serves, as names.</param>
/// <param name="IsConfigured">Whether the host holds the configuration the provider needs.</param>
/// <param name="Feed">Provenance feed identifier the provider records.</param>
public sealed record ConnectorAvailabilityModel(
    string ProviderId,
    string DisplayName,
    IReadOnlyList<string> Categories,
    bool IsConfigured,
    string Feed);

/// <summary>One recorded artifact as the client reads it (<c>WAVE-3.40</c>, <c>DEC-164</c>).</summary>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File name within the class.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="SizeBytes">Payload size in bytes.</param>
/// <param name="Sha256">SHA-256 of the payload.</param>
/// <param name="StoredAt">Instant the artifact was catalogued.</param>
/// <param name="CatalogPath">Container-relative catalog path.</param>
public sealed record OpportunityArtifactModel(
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset StoredAt,
    string CatalogPath);
