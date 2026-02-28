namespace AcrSoftDelete.Core.Configuration;

/// <summary>
/// Root configuration options for the ACR Soft-Delete tool.
/// Bound from appsettings.json section "SoftDelete".
/// </summary>
public sealed class SoftDeleteOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "SoftDelete";

    /// <summary>Login server name of the archive registry (e.g., "myarchive.azurecr.io").</summary>
    public string ArchiveRegistryName { get; set; } = string.Empty;

    /// <summary>Azure Resource ID of the archive registry.</summary>
    public string ArchiveRegistryResourceId { get; set; } = string.Empty;

    /// <summary>Default retention period in days for soft-deleted images.</summary>
    public int DefaultRetentionDays { get; set; } = 30;

    /// <summary>CRON expression for the purge schedule.</summary>
    public string PurgeCronSchedule { get; set; } = "0 0 2 * * *";

    /// <summary>Maximum number of retry attempts for ImportImage operations.</summary>
    public int MaxRetryCount { get; set; } = 5;

    /// <summary>Source registries to monitor for delete events.</summary>
    public List<RegistryOptions> SourceRegistries { get; set; } = new();
}

/// <summary>
/// Configuration for an individual source registry.
/// </summary>
public sealed class RegistryOptions
{
    /// <summary>Login server name (e.g., "myprod.azurecr.io").</summary>
    public string RegistryName { get; set; } = string.Empty;

    /// <summary>Azure Resource ID of this registry.</summary>
    public string ResourceId { get; set; } = string.Empty;

    /// <summary>Override retention days for this specific registry (null = use default).</summary>
    public int? RetentionDays { get; set; }
}
