namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Metadata stored with archived images to track their deletion context.
/// </summary>
public sealed class SoftDeleteMetadata
{
    /// <summary>FQDN of the source registry where the image was deleted.</summary>
    public string SourceRegistry { get; set; } = string.Empty;

    /// <summary>Original repository name in the source registry.</summary>
    public string SourceRepository { get; set; } = string.Empty;

    /// <summary>Original tag (may be null for untagged manifests).</summary>
    public string? OriginalTag { get; set; }

    /// <summary>Original SHA256 manifest digest.</summary>
    public string OriginalDigest { get; set; } = string.Empty;

    /// <summary>Timestamp when the image was deleted.</summary>
    public DateTimeOffset DeletedAt { get; set; }

    /// <summary>Configured retention period at the time of deletion.</summary>
    public int TtlDays { get; set; }

    /// <summary>Computed expiration timestamp (DeletedAt + TtlDays).</summary>
    public DateTimeOffset ExpiresAt => DeletedAt.AddDays(TtlDays);
}
