namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Represents a soft-deleted image stored in the archive registry.
/// </summary>
public sealed class ArchivedImage
{
    /// <summary>Repository name in the archive registry.</summary>
    public string Repository { get; set; } = string.Empty;

    /// <summary>Tag in the archive registry.</summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>SHA256 digest of the archived manifest.</summary>
    public string Digest { get; set; } = string.Empty;

    /// <summary>Metadata associated with the soft-deleted image.</summary>
    public SoftDeleteMetadata Metadata { get; set; } = new();
}
