using System.Globalization;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Manages archive tag naming conventions and metadata parsing.
/// </summary>
public sealed class MetadataService : IMetadataService
{
    private const string DeletedSuffix = "-deleted-";
    private const string TimestampFormat = "yyyyMMddHHmmss";

    /// <inheritdoc />
    public string GenerateArchiveTag(string? originalTag, DateTimeOffset deletedAt)
    {
        var tagBase = originalTag ?? "untagged";
        var timestamp = deletedAt.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        return $"{tagBase}{DeletedSuffix}{timestamp}";
    }

    /// <inheritdoc />
    public SoftDeleteMetadata? ParseArchiveTag(string archiveTag)
    {
        if (string.IsNullOrEmpty(archiveTag))
            return null;

        var deletedIndex = archiveTag.LastIndexOf(DeletedSuffix, StringComparison.Ordinal);
        if (deletedIndex < 0)
            return null;

        var timestampStr = archiveTag[(deletedIndex + DeletedSuffix.Length)..];
        if (!DateTime.TryParseExact(timestampStr, TimestampFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var deletedAt))
            return null;

        var originalTag = archiveTag[..deletedIndex];
        if (originalTag == "untagged")
            originalTag = null;

        return new SoftDeleteMetadata
        {
            OriginalTag = originalTag,
            DeletedAt = new DateTimeOffset(deletedAt, TimeSpan.Zero)
        };
    }

    /// <inheritdoc />
    public bool IsExpired(SoftDeleteMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        return DateTimeOffset.UtcNow >= metadata.ExpiresAt;
    }
}
