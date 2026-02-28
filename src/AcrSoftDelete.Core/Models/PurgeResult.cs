namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Summary of a purge run.
/// </summary>
public sealed class PurgeResult
{
    /// <summary>Total number of archived images evaluated.</summary>
    public int TotalEvaluated { get; set; }

    /// <summary>Number of images permanently deleted (expired).</summary>
    public int TotalPurged { get; set; }

    /// <summary>Number of images retained (still within retention period).</summary>
    public int TotalRetained { get; set; }

    /// <summary>Number of images that failed to purge.</summary>
    public int TotalFailed { get; set; }

    /// <summary>Details of any failures.</summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>Duration of the purge operation.</summary>
    public TimeSpan Duration { get; set; }
}
