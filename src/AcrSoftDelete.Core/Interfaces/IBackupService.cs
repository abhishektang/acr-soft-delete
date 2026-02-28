using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Orchestrates the backup of deleted images to the archive registry.
/// </summary>
public interface IBackupService
{
    /// <summary>
    /// Backs up a deleted image to the archive registry.
    /// </summary>
    /// <param name="deleteEvent">The ACR webhook delete event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the backup operation.</returns>
    Task<BackupResult> BackupImageAsync(DeleteEvent deleteEvent, CancellationToken cancellationToken = default);
}
