using System.Diagnostics;
using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Restores soft-deleted images from the archive registry and lists archived images.
/// </summary>
public sealed class RestoreService : IRestoreService
{
    private readonly IRegistryClient _registryClient;
    private readonly IMetadataService _metadataService;
    private readonly IOptions<SoftDeleteOptions> _options;
    private readonly ILogger<RestoreService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="RestoreService"/>.
    /// </summary>
    public RestoreService(
        IRegistryClient registryClient,
        IMetadataService metadataService,
        IOptions<SoftDeleteOptions> options,
        ILogger<RestoreService> logger)
    {
        _registryClient = registryClient ?? throw new ArgumentNullException(nameof(registryClient));
        _metadataService = metadataService ?? throw new ArgumentNullException(nameof(metadataService));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<RestoreResult> RestoreImageAsync(RestoreRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var stopwatch = Stopwatch.StartNew();
        var config = _options.Value;

        try
        {
            ArchivedImage? match;

            // If an archive reference was provided (repo:tag), look it up directly
            if (!string.IsNullOrEmpty(request.ArchiveReference))
            {
                var parts = request.ArchiveReference.Split(':', 2);
                if (parts.Length != 2)
                {
                    stopwatch.Stop();
                    return RestoreResult.Failed(
                        $"Invalid archive reference '{request.ArchiveReference}'. Expected format: repository:archiveTag",
                        stopwatch.Elapsed);
                }

                var archiveRepo = parts[0];
                var archiveTag = parts[1];

                _logger.LogInformation("Restoring archive reference {Repo}:{Tag}", archiveRepo, archiveTag);

                var metadata = _metadataService.ParseArchiveTag(archiveTag);
                if (metadata is null)
                {
                    stopwatch.Stop();
                    return RestoreResult.Failed(
                        $"Could not parse archive tag '{archiveTag}'",
                        stopwatch.Elapsed);
                }

                if (metadata.TtlDays <= 0)
                    metadata.TtlDays = config.DefaultRetentionDays;

                match = new ArchivedImage
                {
                    Repository = archiveRepo,
                    Tag = archiveTag,
                    Metadata = metadata
                };
            }
            else
            {
                _logger.LogInformation("Searching archive for image with digest {Digest}", request.OriginalDigest);

                var archivedImages = await ListArchivedImagesAsync(cancellationToken: cancellationToken);
                match = archivedImages.FirstOrDefault(img =>
                    img.Metadata.OriginalDigest.Equals(request.OriginalDigest, StringComparison.OrdinalIgnoreCase));
            }

            if (match is null)
            {
                stopwatch.Stop();
                return RestoreResult.Failed(
                    $"No archived image found with digest {request.OriginalDigest}",
                    stopwatch.Elapsed);
            }

            // Determine target
            var targetRegistry = request.TargetRegistry
                ?? (string.IsNullOrEmpty(match.Metadata.SourceRegistry) ? null : match.Metadata.SourceRegistry)
                ?? config.SourceRegistries.FirstOrDefault()?.RegistryName
                ?? string.Empty;
            var targetTag = request.TargetTag ?? match.Metadata.OriginalTag ?? "restored";
            // Use the archive repo name as source repository when metadata doesn't have it
            var sourceRepo = string.IsNullOrEmpty(match.Metadata.SourceRepository)
                ? match.Repository
                : match.Metadata.SourceRepository;

            // Find the resource ID for the target registry
            var targetResourceId = config.SourceRegistries
                .FirstOrDefault(r => r.RegistryName.Equals(targetRegistry, StringComparison.OrdinalIgnoreCase))
                ?.ResourceId;

            if (string.IsNullOrEmpty(targetResourceId))
            {
                stopwatch.Stop();
                return RestoreResult.Failed(
                    $"Target registry '{targetRegistry}' not found in configuration",
                    stopwatch.Elapsed);
            }

            // Import from archive back to production
            await _registryClient.ImportImageAsync(
                sourceRegistryUri: config.ArchiveRegistryName,
                sourceImage: $"{match.Repository}:{match.Tag}",
                targetRegistryResourceId: targetResourceId,
                targetTag: $"{sourceRepo}:{targetTag}",
                sourceRegistryResourceId: config.ArchiveRegistryResourceId,
                cancellationToken: cancellationToken);

            stopwatch.Stop();

            _logger.LogInformation(
                "Successfully restored {Repository}:{Tag} to {TargetRegistry} in {Duration}ms",
                sourceRepo,
                targetTag,
                targetRegistry,
                stopwatch.ElapsedMilliseconds);

            return RestoreResult.Succeeded(targetRegistry, targetTag, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to restore image with digest {Digest}", request.OriginalDigest);
            return RestoreResult.Failed(ex.Message, stopwatch.Elapsed);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ArchivedImage>> ListArchivedImagesAsync(ListFilter? filter = null, CancellationToken cancellationToken = default)
    {
        var config = _options.Value;
        var results = new List<ArchivedImage>();

        var repositories = await _registryClient.ListRepositoriesAsync(
            config.ArchiveRegistryName, cancellationToken);

        foreach (var repo in repositories)
        {
            if (filter?.Repository is not null &&
                !repo.Contains(filter.Repository, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var tags = await _registryClient.ListTagsAsync(
                config.ArchiveRegistryName, repo, cancellationToken);

            foreach (var tag in tags)
            {
                var metadata = _metadataService.ParseArchiveTag(tag);
                if (metadata is null) continue;

                // Apply configured retention when the tag doesn't encode a TTL
                if (metadata.TtlDays <= 0)
                {
                    metadata.TtlDays = config.DefaultRetentionDays;
                }

                // Apply filters
                if (filter?.SourceRegistry is not null &&
                    !metadata.SourceRegistry.Equals(filter.SourceRegistry, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (filter?.From.HasValue == true && metadata.DeletedAt < filter.From.Value)
                    continue;

                if (filter?.To.HasValue == true && metadata.DeletedAt > filter.To.Value)
                    continue;

                results.Add(new ArchivedImage
                {
                    Repository = repo,
                    Tag = tag,
                    Metadata = metadata
                });
            }
        }

        return results.AsReadOnly();
    }
}
