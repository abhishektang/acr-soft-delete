using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Orchestrates the restoration of soft-deleted images from the archive.
/// </summary>
public interface IRestoreService
{
    /// <summary>
    /// Restores a soft-deleted image from the archive back to a production registry.
    /// </summary>
    /// <param name="request">The restore request parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the restore operation.</returns>
    Task<RestoreResult> RestoreImageAsync(RestoreRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all archived (soft-deleted) images matching the specified filter.
    /// </summary>
    /// <param name="filter">Filter criteria for listing images.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A read-only list of archived images.</returns>
    Task<IReadOnlyList<ArchivedImage>> ListArchivedImagesAsync(ListFilter? filter = null, CancellationToken cancellationToken = default);
}
