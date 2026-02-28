namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Result of a backup operation.
/// </summary>
public sealed class BackupResult
{
    /// <summary>Whether the backup completed successfully.</summary>
    public bool Success { get; set; }

    /// <summary>The archive tag assigned to the backed-up image.</summary>
    public string? ArchiveTag { get; set; }

    /// <summary>Error message if the backup failed.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Duration of the backup operation.</summary>
    public TimeSpan Duration { get; set; }

    /// <summary>Creates a successful result.</summary>
    public static BackupResult Succeeded(string archiveTag, TimeSpan duration) =>
        new() { Success = true, ArchiveTag = archiveTag, Duration = duration };

    /// <summary>Creates a failed result.</summary>
    public static BackupResult Failed(string error, TimeSpan duration) =>
        new() { Success = false, ErrorMessage = error, Duration = duration };
}
