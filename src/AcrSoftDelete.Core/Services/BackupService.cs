using System.Diagnostics;
using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Backs up deleted images to the archive registry using the ImportImage API.
/// </summary>
public sealed class BackupService : IBackupService
{
    private readonly IRegistryClient _registryClient;
    private readonly IMetadataService _metadataService;
    private readonly IOptions<SoftDeleteOptions> _options;
    private readonly ILogger<BackupService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="BackupService"/>.
    /// </summary>
    public BackupService(
        IRegistryClient registryClient,
        IMetadataService metadataService,
        IOptions<SoftDeleteOptions> options,
        ILogger<BackupService> logger)
    {
        _registryClient = registryClient ?? throw new ArgumentNullException(nameof(registryClient));
        _metadataService = metadataService ?? throw new ArgumentNullException(nameof(metadataService));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<BackupResult> BackupImageAsync(DeleteEvent deleteEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(deleteEvent);

        var stopwatch = Stopwatch.StartNew();
        var config = _options.Value;

        try
        {
            _logger.LogInformation(
                "Starting backup for {Repository}:{Tag} (digest: {Digest}) from {Registry}",
                deleteEvent.Target.Repository,
                deleteEvent.Target.Tag ?? "<untagged>",
                deleteEvent.Target.Digest,
                deleteEvent.Request.Host);

            // Generate the archive tag
            var archiveTag = _metadataService.GenerateArchiveTag(
                deleteEvent.Target.Tag,
                deleteEvent.Timestamp);

            // Build source image reference
            var sourceImage = string.IsNullOrEmpty(deleteEvent.Target.Tag)
                ? $"{deleteEvent.Target.Repository}@{deleteEvent.Target.Digest}"
                : $"{deleteEvent.Target.Repository}:{deleteEvent.Target.Tag}";

            // Resolve the source registry's resource ID for cross-registry auth
            var sourceResourceId = config.SourceRegistries
                .FirstOrDefault(r => deleteEvent.Request.Host
                    .Contains(r.RegistryName, StringComparison.OrdinalIgnoreCase))
                ?.ResourceId;

            // Import image from production to archive
            await _registryClient.ImportImageAsync(
                sourceRegistryUri: deleteEvent.Request.Host,
                sourceImage: sourceImage,
                targetRegistryResourceId: config.ArchiveRegistryResourceId,
                targetTag: $"{deleteEvent.Target.Repository}:{archiveTag}",
                sourceRegistryResourceId: sourceResourceId,
                cancellationToken: cancellationToken);

            stopwatch.Stop();

            _logger.LogInformation(
                "Successfully backed up {Repository}:{Tag} → archive:{ArchiveTag} in {Duration}ms",
                deleteEvent.Target.Repository,
                deleteEvent.Target.Tag ?? "<untagged>",
                archiveTag,
                stopwatch.ElapsedMilliseconds);

            return BackupResult.Succeeded(archiveTag, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            _logger.LogError(ex,
                "Failed to backup {Repository}:{Tag} from {Registry} after {Duration}ms",
                deleteEvent.Target.Repository,
                deleteEvent.Target.Tag ?? "<untagged>",
                deleteEvent.Request.Host,
                stopwatch.ElapsedMilliseconds);

            return BackupResult.Failed(ex.Message, stopwatch.Elapsed);
        }
    }
}
