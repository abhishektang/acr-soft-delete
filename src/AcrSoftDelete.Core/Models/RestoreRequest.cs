namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Input parameters for a restore operation.
/// </summary>
public sealed class RestoreRequest
{
    /// <summary>Original digest of the image to restore (SHA256).</summary>
    public string OriginalDigest { get; set; } = string.Empty;

    /// <summary>Archive reference in the form "repository:archiveTag" for direct restore.</summary>
    public string? ArchiveReference { get; set; }

    /// <summary>Optional: override the target registry (defaults to original source).</summary>
    public string? TargetRegistry { get; set; }

    /// <summary>Optional: override the restored tag name.</summary>
    public string? TargetTag { get; set; }
}
