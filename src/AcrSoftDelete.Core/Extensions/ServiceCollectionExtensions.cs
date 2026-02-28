using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AcrSoftDelete.Core.Extensions;

/// <summary>
/// Extension methods for registering Core services with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all AcrSoftDelete.Core services with the DI container.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddAcrSoftDeleteCore(this IServiceCollection services)
    {
        services.AddSingleton<IMetadataService, MetadataService>();
        services.AddSingleton<IWebhookValidator, WebhookValidator>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<IRestoreService, RestoreService>();
        services.AddScoped<IPurgeService, PurgeService>();

        return services;
    }
}
