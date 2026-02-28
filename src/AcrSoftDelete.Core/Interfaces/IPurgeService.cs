using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Orchestrates the cleanup of expired archived images.
/// </summary>
public interface IPurgeService
{
    /// <summary>
    /// Permanently deletes all archived images that have exceeded their retention period.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Summary of the purge operation.</returns>
    Task<PurgeResult> PurgeExpiredImagesAsync(CancellationToken cancellationToken = default);
}
