using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Manages metadata stored with archived images in the archive registry.
/// </summary>
public interface IMetadataService
{
    /// <summary>
    /// Generates the archive tag name for a deleted image.
    /// </summary>
    /// <param name="originalTag">Original image tag (may be null).</param>
    /// <param name="deletedAt">Timestamp of deletion.</param>
    /// <returns>Archive tag string.</returns>
    string GenerateArchiveTag(string? originalTag, DateTimeOffset deletedAt);

    /// <summary>
    /// Parses soft-delete metadata from an archive tag name.
    /// </summary>
    /// <param name="archiveTag">The archive tag to parse.</param>
    /// <returns>Parsed metadata, or null if the tag is not a valid archive tag.</returns>
    SoftDeleteMetadata? ParseArchiveTag(string archiveTag);

    /// <summary>
    /// Determines whether an archived image has exceeded its retention period.
    /// </summary>
    /// <param name="metadata">The image's soft-delete metadata.</param>
    /// <returns>True if the image should be purged.</returns>
    bool IsExpired(SoftDeleteMetadata metadata);
}
