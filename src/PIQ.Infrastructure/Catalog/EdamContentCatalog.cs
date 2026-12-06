using System.Text.Json;
using Edam.Data.Catalog.Contracts;
using Edam.Data.Catalog.MsSql;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PIQ.Domain.Content;
using PIQ.Domain.Interfaces;

namespace PIQ.Infrastructure.Catalog;

/// <summary>
/// Adapter from PIQ's <see cref="IContentCatalog"/> contract to <c>Edam.Data.Catalog</c> (WI-0009).
/// <para>
/// Addressing follows the catalog's location model: a single container (<c>PIQ.Content</c>) holds a tree of
/// <c>/{opportunityId}/{category}/{fileName}</c>. The payload bytes live in the catalog's
/// <see cref="IContentStore"/> seam, while a data leaf on the category branch records the artifact metadata.
/// Neither the caller nor the domain contracts ever learn which back-end serves the bytes.
/// </para>
/// </summary>
public sealed class EdamContentCatalog : IContentCatalog
{
    private static readonly JsonSerializerOptions MetadataSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ICatalogStore _store;
    private readonly IContentStore _contentStore;
    private readonly ContentCatalogOptions _options;
    private readonly ILogger<EdamContentCatalog> _logger;
    private readonly SemaphoreSlim _containerGate = new(1, 1);

    private ContainerInfo? _container;

    /// <summary>Creates the adapter.</summary>
    /// <param name="store">Catalog metadata store (containers, branches, data leaves).</param>
    /// <param name="contentStore">Catalog content seam (artifact bytes).</param>
    /// <param name="options">Catalog configuration.</param>
    /// <param name="logger">Optional logger.</param>
    public EdamContentCatalog(
        ICatalogStore store,
        IContentStore contentStore,
        ContentCatalogOptions options,
        ILogger<EdamContentCatalog>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(contentStore);
        ArgumentNullException.ThrowIfNull(options);

        _store = store;
        _contentStore = contentStore;
        _options = options;
        _logger = logger ?? NullLogger<EdamContentCatalog>.Instance;
    }

    /// <inheritdoc />
    public async Task<ContentArtifactInfo> StoreAsync(
        ContentArtifactUpload upload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);

        if (upload.OpportunityId == Guid.Empty)
        {
            throw new ArgumentException("An artifact must belong to a canonical opportunity.", nameof(upload));
        }

        if (!Enum.IsDefined(upload.Category))
        {
            throw new ArgumentException($"Unknown artifact category '{upload.Category}'.", nameof(upload));
        }

        var fileName = SanitizeFileName(upload.FileName);
        var container = await GetContainerAsync(cancellationToken).ConfigureAwait(false);
        var branch = await EnsureBranchAsync(container, upload.OpportunityId, upload.Category, cancellationToken)
            .ConfigureAwait(false);

        var path = BuildPath(upload.OpportunityId, upload.Category, fileName);

        // One pass, no full-payload copy in this adapter: the size and SHA-256 are computed as the content
        // provider drains the upload stream (WAVE-1.8 hardening).
        string sha256;
        long size;

        using (var hashing = new HashingReadStream(upload.Content))
        {
            await _contentStore.WriteAsync(path, hashing, cancellationToken).ConfigureAwait(false);

            size = hashing.BytesRead;
            sha256 = hashing.GetHashHex();
        }

        var info = new ContentArtifactInfo(
            upload.OpportunityId,
            upload.Category,
            fileName,
            string.IsNullOrWhiteSpace(upload.ContentType) ? "application/octet-stream" : upload.ContentType,
            size,
            sha256,
            DateTimeOffset.UtcNow,
            path,
            container.ContainerId);

        // The data leaf is the catalogue's own metadata record; re-storing replaces its value.
        var metadata = JsonSerializer.Serialize(info, MetadataSerializerOptions);
        var existing = _store.GetDataByName(branch.Id, fileName);

        if (existing is null)
        {
            _store.CreateDataLeaf(branch, fileName, dataValue: metadata);
        }
        else
        {
            _store.DeleteData(existing.Id);
            _store.CreateDataLeaf(branch, fileName, dataValue: metadata);
        }

        _logger.LogInformation(
            "Catalogued {Category} artifact {FileName} ({Size} bytes) for opportunity {OpportunityId} at {CatalogPath}.",
            upload.Category,
            fileName,
            size,
            upload.OpportunityId,
            path);

        return info;
    }

    /// <inheritdoc />
    public async Task<ContentArtifactInfo?> GetInfoAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var branch = await FindBranchAsync(opportunityId, category, cancellationToken).ConfigureAwait(false);

        if (branch is null)
        {
            return null;
        }

        var leaf = _store.GetDataByName(branch.Id, SanitizeFileName(fileName));

        if (string.IsNullOrWhiteSpace(leaf?.Value))
        {
            return null;
        }

        return JsonSerializer.Deserialize<ContentArtifactInfo>(leaf.Value, MetadataSerializerOptions);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContentArtifactInfo>> ListAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (opportunityId == Guid.Empty)
        {
            throw new ArgumentException("An opportunity id is required.", nameof(opportunityId));
        }

        var artifacts = new List<ContentArtifactInfo>();

        foreach (var category in Enum.GetValues<ContentArtifactCategory>())
        {
            var branch = await FindBranchAsync(opportunityId, category, cancellationToken).ConfigureAwait(false);

            if (branch is null)
            {
                continue;
            }

            var leaves = await _store.GetItemDataAsync(branch.Id, cancellationToken).ConfigureAwait(false);

            foreach (var leaf in leaves)
            {
                if (string.IsNullOrWhiteSpace(leaf.Value))
                {
                    continue;
                }

                var info = JsonSerializer.Deserialize<ContentArtifactInfo>(leaf.Value, MetadataSerializerOptions);

                if (info is not null)
                {
                    artifacts.Add(info);
                }
            }
        }

        return artifacts
            .OrderByDescending(artifact => artifact.StoredAt)
            .ToArray();
    }
    /// <inheritdoc />
    public Task<Stream?> OpenReadAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        return _contentStore.OpenReadAsync(
            BuildPath(opportunityId, category, SanitizeFileName(fileName)),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        return _contentStore.ExistsAsync(
            BuildPath(opportunityId, category, SanitizeFileName(fileName)),
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var safeName = SanitizeFileName(fileName);
        var payloadRemoved = await _contentStore
            .DeleteAsync(BuildPath(opportunityId, category, safeName), cancellationToken)
            .ConfigureAwait(false);

        var branch = await FindBranchAsync(opportunityId, category, cancellationToken).ConfigureAwait(false);
        var leaf = branch is null ? null : _store.GetDataByName(branch.Id, safeName);
        var metadataRemoved = leaf is not null && _store.DeleteData(leaf.Id);

        _logger.LogInformation(
            "Removed {Category} artifact {FileName} for opportunity {OpportunityId}: payload={PayloadRemoved}, metadata={MetadataRemoved}.",
            category,
            safeName,
            opportunityId,
            payloadRemoved,
            metadataRemoved);

        return payloadRemoved || metadataRemoved;
    }

    /// <inheritdoc />
    public async Task<ContentArtifactPurgeResult> PurgeAsync(
        Guid opportunityId,
        CancellationToken cancellationToken = default)
    {
        if (opportunityId == Guid.Empty)
        {
            throw new ArgumentException("An opportunity id is required.", nameof(opportunityId));
        }

        var payloadsDeleted = 0;
        var metadataDeleted = 0;
        var branchesRetained = 0;

        foreach (var category in Enum.GetValues<ContentArtifactCategory>())
        {
            var branch = await FindBranchAsync(opportunityId, category, cancellationToken).ConfigureAwait(false);

            if (branch is null)
            {
                continue;
            }

            var leaves = await _store.GetItemDataAsync(branch.Id, cancellationToken).ConfigureAwait(false);

            foreach (var leaf in leaves)
            {
                if (string.IsNullOrWhiteSpace(leaf.Name))
                {
                    continue;
                }

                var removed = await _contentStore
                    .DeleteAsync(BuildPath(opportunityId, category, leaf.Name), cancellationToken)
                    .ConfigureAwait(false);

                if (removed)
                {
                    payloadsDeleted++;
                }

                if (_store.DeleteData(leaf.Id))
                {
                    metadataDeleted++;
                }
            }

            if (!await TryDeleteItemAsync(branch, cancellationToken).ConfigureAwait(false))
            {
                branchesRetained++;
            }
        }

        var result = new ContentArtifactPurgeResult(payloadsDeleted, metadataDeleted, branchesRetained);

        _logger.LogInformation(
            "Purged {Category} artifacts for opportunity {OpportunityId}: payloads={Payloads}, metadata={Metadata}, branchesRetained={Retained}.",
            "all",
            opportunityId,
            result.PayloadsDeleted,
            result.MetadataDeleted,
            result.BranchesRetained);

        return result;
    }

    /// <summary>
    /// Deletes a branch through the contract's synchronous <c>DeleteItem</c>. Both shipped providers implement it;
    /// the earlier type probe in this adapter was unnecessary (the contract had the capability all along).
    /// </summary>
    private Task<bool> TryDeleteItemAsync(ItemInfo item, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_store.DeleteItem(item.Id));
    }

    /// <summary>Container-relative catalog path: <c>/{opportunityId}/{category}/{fileName}</c>.</summary>
    private static string BuildPath(Guid opportunityId, ContentArtifactCategory category, string fileName)
        => $"/{opportunityId:N}/{category}/{fileName}";

    /// <summary>
    /// A catalog file name must be a single path segment: anything that could escape the container's tree is
    /// rejected rather than silently normalised into a different location.
    /// </summary>
    private static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("An artifact file name is required.", nameof(fileName));
        }

        var name = fileName.Trim();

        if (name.Contains('/', StringComparison.Ordinal) ||
            name.Contains('\\', StringComparison.Ordinal) ||
            name is "." or "..")
        {
            throw new ArgumentException(
                $"Artifact file name '{fileName}' must be a single path segment.",
                nameof(fileName));
        }

        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name;
    }

    private async Task<ContainerInfo> GetContainerAsync(CancellationToken cancellationToken)
    {
        if (_container is not null)
        {
            return _container;
        }

        await _containerGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_container is null)
            {
                var existing = await _store
                    .GetContainerAsync(_options.ContainerId, ct: cancellationToken)
                    .ConfigureAwait(false);

                _container = existing ?? _store.EnlistContainer(
                    _options.ContainerId,
                    _options.ContainerDescription,
                    null,
                    ResolveContainerType());
            }

            return _container;
        }
        finally
        {
            _containerGate.Release();
        }
    }

    private async Task<ItemInfo> EnsureBranchAsync(
        ContainerInfo container,
        Guid opportunityId,
        ContentArtifactCategory category,
        CancellationToken cancellationToken)
    {
        var branch = await _store
            .GetItemByPathAsync($"/{opportunityId:N}/{category}", cancellationToken)
            .ConfigureAwait(false);

        if (branch is not null)
        {
            return branch;
        }

        return await _store
            .CreateBranchAsync(
                $"/{opportunityId:N}/{category}",
                $"{category} artifacts for opportunity {opportunityId}",
                container.Id,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private Task<ItemInfo?> FindBranchAsync(
        Guid opportunityId,
        ContentArtifactCategory category,
        CancellationToken cancellationToken)
        => _store.GetItemByPathAsync($"/{opportunityId:N}/{category}", cancellationToken);

    /// <summary>Maps the catalog's own back-end name onto the <see cref="ContainerType"/> vocabulary.</summary>
    private ContainerType ResolveContainerType()
        => _store.DescribeStore().ToLowerInvariant() switch
        {
            "filesystem" => ContainerType.FileSystem,
            "mssql" => ContainerType.MsSql,
            "postgres" => ContainerType.PostgreSql,
            "service" => ContainerType.Service,
            _ => ContainerType.DataContext,
        };
}
