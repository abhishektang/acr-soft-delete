namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Result of a restore operation.
/// </summary>
public sealed class RestoreResult
{
    /// <summary>Whether the restore completed successfully.</summary>
    public bool Success { get; set; }

    /// <summary>The target registry where the image was restored.</summary>
    public string? TargetRegistry { get; set; }

    /// <summary>The tag restored in the target registry.</summary>
    public string? RestoredTag { get; set; }

    /// <summary>Error message if the restore failed.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Duration of the restore operation.</summary>
    public TimeSpan Duration { get; set; }

    /// <summary>Creates a successful result.</summary>
    public static RestoreResult Succeeded(string targetRegistry, string tag, TimeSpan duration) =>
        new() { Success = true, TargetRegistry = targetRegistry, RestoredTag = tag, Duration = duration };

    /// <summary>Creates a failed result.</summary>
    public static RestoreResult Failed(string error, TimeSpan duration) =>
        new() { Success = false, ErrorMessage = error, Duration = duration };
}
