namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Filter criteria for listing archived images.
/// </summary>
public sealed class ListFilter
{
    /// <summary>Filter by repository name (null = all repositories).</summary>
    public string? Repository { get; set; }

    /// <summary>Filter by source registry (null = all registries).</summary>
    public string? SourceRegistry { get; set; }

    /// <summary>Show images deleted after this date (inclusive).</summary>
    public DateTimeOffset? From { get; set; }

    /// <summary>Show images deleted before this date (inclusive).</summary>
    public DateTimeOffset? To { get; set; }
}
