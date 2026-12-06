using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;
using PIQ.Domain.Security;

namespace PIQ.WebAPI.Endpoints;

/// <summary>
/// The administrator's catalog (<c>WAVE-3.41</c>, <c>WI-0221</c>, <c>DEC-165</c>): what the platform is holding across every tracked
/// opportunity, and the removal of **one** artifact — never the whole record, which is the purge (<c>DEC-153</c>).
/// </summary>
public static class CatalogEndpoints
{
    /// <summary>Maps <c>/api/catalog/artifacts</c> and its delete counterpart.</summary>
    /// <param name="app">Application to extend.</param>
    /// <returns>The same application for chaining.</returns>
    public static WebApplication MapPiqCatalogEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/api/catalog/artifacts", async (
                Guid? opportunityId,
                string? category,
                IOpportunityRepository opportunities,
                IContentCatalog catalog,
                CancellationToken cancellationToken) =>
            {
                if (!string.IsNullOrWhiteSpace(category) &&
                    !Enum.TryParse<ContentArtifactCategory>(category, ignoreCase: true, out _))
                {
                    return Results.Problem(
                        title: "Unknown artifact category.",
                        detail: $"'{category}' is not an artifact category.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var tracks = await opportunities
                    .QueryAsync(new OpportunityQueryFilter(Take: OpportunityQueryFilter.MaxTake), cancellationToken)
                    .ConfigureAwait(false);

                var entries = new List<CatalogArtifactModel>();

                foreach (var track in tracks)
                {
                    if (opportunityId is { } requested && requested != track.OpportunityId)
                    {
                        continue;
                    }

                    foreach (var artifact in await catalog.ListAsync(track.OpportunityId, cancellationToken).ConfigureAwait(false))
                    {
                        if (!string.IsNullOrWhiteSpace(category) &&
                            !string.Equals(artifact.Category.ToString(), category, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        entries.Add(new CatalogArtifactModel(
                            track.OpportunityId,
                            track.Identity.Symbol,
                            artifact.Category.ToString(),
                            artifact.FileName,
                            artifact.ContentType,
                            artifact.SizeBytes,
                            artifact.Sha256,
                            artifact.StoredAt,
                            artifact.CatalogPath));
                    }
                }

                return Results.Ok(entries
                    .OrderByDescending(entry => entry.StoredAt)
                    .ToArray());
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("ListCatalogArtifacts")
            .WithSummary(
                "Lists every artifact the content catalog holds across the tracked opportunities, newest first, with its ticker. " +
                "Filterable by opportunity and category. Requires the Administration.Manage capability.");

        app.MapDelete("/api/opportunities/{opportunityId:guid}/artifacts/{category}/{fileName}", async (
                Guid opportunityId,
                string category,
                string fileName,
                string? confirm,
                HttpContext http,
                IOpportunityRepository opportunities,
                IContentCatalog catalog,
                ILoggerFactory loggers,
                CancellationToken cancellationToken) =>
            {
                if (!Enum.TryParse<ContentArtifactCategory>(category, ignoreCase: true, out var artifactCategory))
                {
                    return Results.Problem(
                        title: "Unknown artifact category.",
                        detail: $"'{category}' is not an artifact category.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                var track = await opportunities.FindByIdAsync(opportunityId, cancellationToken).ConfigureAwait(false);

                if (track is null)
                {
                    return Results.Problem(
                        title: "No such opportunity.",
                        detail: $"No opportunity holds the identifier {opportunityId}.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                var info = await catalog
                    .GetInfoAsync(opportunityId, artifactCategory, fileName, cancellationToken)
                    .ConfigureAwait(false);

                if (info is null)
                {
                    return Results.Problem(
                        title: "No such artifact.",
                        detail: $"The catalog holds no '{fileName}' in {artifactCategory} for this opportunity.",
                        statusCode: StatusCodes.Status404NotFound);
                }

                // The confirmation is the file name typed by hand: a mismatch deletes nothing (DEC-165 point 1).
                if (!string.Equals(confirm?.Trim(), info.FileName, StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Problem(
                        title: "The confirmation does not name the artifact.",
                        detail: $"Type '{info.FileName}' to confirm the deletion; nothing was removed.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var removed = await catalog
                    .DeleteAsync(opportunityId, artifactCategory, info.FileName, cancellationToken)
                    .ConfigureAwait(false);

                loggers.CreateLogger("PIQ.WebAPI.Endpoints.Catalog")
                    .LogWarning(
                        "ARTIFACT DELETE: {Actor} removed {Category}/{FileName} ({Size} bytes) for {Symbol} ({OpportunityId}) (WI-0221, DEC-165)",
                        http.User.ToSecurityPrincipal().Name,
                        info.Category,
                        info.FileName,
                        info.SizeBytes,
                        track.Identity.Symbol,
                        opportunityId);

                return Results.Ok(new CatalogArtifactDeletion(
                    opportunityId,
                    track.Identity.Symbol,
                    info.Category.ToString(),
                    info.FileName,
                    info.SizeBytes,
                    removed));
            })
            .RequireAuthorization(PiqCapabilities.AdministrationManage)
            .WithName("DeleteCatalogArtifact")
            .WithSummary(
                "Removes one recorded artifact — its payload and its metadata — when the confirmation names its file. The whole-record " +
                "act is the purge. Requires the Administration.Manage capability; an unknown artifact is 404, a wrong confirmation 400.");

        return app;
    }
}

/// <summary>One artifact as an administrator's list shows it (<c>DEC-165</c>).</summary>
/// <param name="OpportunityId">Opportunity the artifact belongs to.</param>
/// <param name="Symbol">Ticker of that opportunity.</param>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File name within the class.</param>
/// <param name="ContentType">Media type of the payload.</param>
/// <param name="SizeBytes">Payload size in bytes.</param>
/// <param name="Sha256">SHA-256 of the payload.</param>
/// <param name="StoredAt">Instant the artifact was catalogued.</param>
/// <param name="CatalogPath">Container-relative catalog path.</param>
public sealed record CatalogArtifactModel(
    Guid OpportunityId,
    string Symbol,
    string Category,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    DateTimeOffset StoredAt,
    string CatalogPath);

/// <summary>What one artifact deletion removed (<c>DEC-165</c>).</summary>
/// <param name="OpportunityId">Opportunity the artifact belonged to.</param>
/// <param name="Symbol">Ticker of that opportunity.</param>
/// <param name="Category">Artifact class.</param>
/// <param name="FileName">File that was removed.</param>
/// <param name="SizeBytes">Payload size that was removed.</param>
/// <param name="Removed">Whether the catalog confirmed the removal.</param>
public sealed record CatalogArtifactDeletion(
    Guid OpportunityId,
    string Symbol,
    string Category,
    string FileName,
    long SizeBytes,
    bool Removed);
