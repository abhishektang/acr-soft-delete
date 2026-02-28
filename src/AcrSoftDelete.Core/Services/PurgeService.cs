using System.Diagnostics;
using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Purges expired archived images from the archive registry.
/// </summary>
public sealed class PurgeService : IPurgeService
{
    private readonly IRegistryClient _registryClient;
    private readonly IMetadataService _metadataService;
    private readonly IOptions<SoftDeleteOptions> _options;
    private readonly ILogger<PurgeService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="PurgeService"/>.
    /// </summary>
    public PurgeService(
        IRegistryClient registryClient,
        IMetadataService metadataService,
        IOptions<SoftDeleteOptions> options,
        ILogger<PurgeService> logger)
    {
        _registryClient = registryClient ?? throw new ArgumentNullException(nameof(registryClient));
        _metadataService = metadataService ?? throw new ArgumentNullException(nameof(metadataService));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<PurgeResult> PurgeExpiredImagesAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var config = _options.Value;
        var result = new PurgeResult();

        _logger.LogInformation("Starting purge of expired archived images from {ArchiveRegistry}",
            config.ArchiveRegistryName);

        try
        {
            var repositories = await _registryClient.ListRepositoriesAsync(
                config.ArchiveRegistryName, cancellationToken);

            foreach (var repo in repositories)
            {
                var tags = await _registryClient.ListTagsAsync(
                    config.ArchiveRegistryName, repo, cancellationToken);

                foreach (var tag in tags)
                {
                    result.TotalEvaluated++;

                    var metadata = _metadataService.ParseArchiveTag(tag);
                    if (metadata is null)
                    {
                        _logger.LogDebug("Skipping non-archive tag: {Repository}:{Tag}", repo, tag);
                        continue;
                    }

                    // Apply configured retention when the tag doesn't encode a TTL
                    if (metadata.TtlDays <= 0)
                    {
                        metadata.TtlDays = config.DefaultRetentionDays;
                    }

                    if (!_metadataService.IsExpired(metadata))
                    {
                        result.TotalRetained++;
                        continue;
                    }

                    try
                    {
                        _logger.LogInformation(
                            "Purging expired image {Repository}:{Tag} (deleted: {DeletedAt}, expired: {ExpiresAt})",
                            repo, tag, metadata.DeletedAt, metadata.ExpiresAt);

                        await _registryClient.DeleteManifestAsync(
                            config.ArchiveRegistryName, repo, tag, cancellationToken);

                        result.TotalPurged++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to purge {Repository}:{Tag}", repo, tag);
                        result.TotalFailed++;
                        result.Errors.Add($"{repo}:{tag} — {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Purge operation failed");
            result.Errors.Add($"Global error: {ex.Message}");
        }

        stopwatch.Stop();
        result.Duration = stopwatch.Elapsed;

        _logger.LogInformation(
            "Purge completed in {Duration}ms: {Purged} purged, {Retained} retained, {Failed} failed out of {Total} evaluated",
            stopwatch.ElapsedMilliseconds,
            result.TotalPurged,
            result.TotalRetained,
            result.TotalFailed,
            result.TotalEvaluated);

        return result;
    }
}
