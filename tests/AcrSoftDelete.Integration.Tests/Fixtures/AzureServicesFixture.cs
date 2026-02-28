using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using AcrSoftDelete.Core.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace AcrSoftDelete.Integration.Tests.Fixtures;

/// <summary>
/// Shared fixture that provides Azure service instances and performs
/// a one-time backup so downstream tests can verify listing, purge, etc.
/// </summary>
public sealed class AzureServicesFixture : IAsyncLifetime
{
    public SoftDeleteOptions Options { get; private set; } = new();
    public IRegistryClient RegistryClient { get; private set; } = null!;
    public IMetadataService MetadataService { get; private set; } = null!;
    public IBackupService BackupService { get; private set; } = null!;
    public IRestoreService RestoreService { get; private set; } = null!;
    public IPurgeService PurgeService { get; private set; } = null!;
    public bool IsConfigured { get; private set; }

    /// <summary>Result of the one-time backup performed during initialization.</summary>
    public BackupResult? InitialBackupResult { get; private set; }

    /// <summary>The delete event used for the initial backup.</summary>
    public DeleteEvent? InitialDeleteEvent { get; private set; }

    public async Task InitializeAsync()
    {
        var loggerFactory = LoggerFactory.Create(builder =>
            builder.AddConsole().SetMinimumLevel(LogLevel.Debug));

        MetadataService = new MetadataService();

        var archiveRegistry = Environment.GetEnvironmentVariable("ACR_SOFTDELETE_ARCHIVE_REGISTRY") ?? "";
        var archiveResourceId = Environment.GetEnvironmentVariable("ACR_SOFTDELETE_ARCHIVE_RESOURCE_ID") ?? "";
        var sourceRegistry = Environment.GetEnvironmentVariable("ACR_SOFTDELETE_SOURCE_REGISTRY") ?? "";
        var sourceResourceId = Environment.GetEnvironmentVariable("ACR_SOFTDELETE_SOURCE_RESOURCE_ID") ?? "";

        IsConfigured = !string.IsNullOrEmpty(archiveRegistry)
            && !string.IsNullOrEmpty(archiveResourceId)
            && !string.IsNullOrEmpty(sourceRegistry)
            && !string.IsNullOrEmpty(sourceResourceId);

        if (!IsConfigured) return;

        Options = new SoftDeleteOptions
        {
            ArchiveRegistryName = archiveRegistry,
            ArchiveRegistryResourceId = archiveResourceId,
            DefaultRetentionDays = 30,
            SourceRegistries = new List<RegistryOptions>
            {
                new() { RegistryName = sourceRegistry, ResourceId = sourceResourceId }
            }
        };

        RegistryClient = new AcrRegistryClient(loggerFactory.CreateLogger<AcrRegistryClient>());
        var optionsWrapper = Microsoft.Extensions.Options.Options.Create(Options);

        BackupService = new BackupService(
            RegistryClient, MetadataService, optionsWrapper,
            loggerFactory.CreateLogger<BackupService>());

        RestoreService = new RestoreService(
            RegistryClient, MetadataService, optionsWrapper,
            loggerFactory.CreateLogger<RestoreService>());

        PurgeService = new PurgeService(
            RegistryClient, MetadataService, optionsWrapper,
            loggerFactory.CreateLogger<PurgeService>());

        // Perform a one-time backup so listing / purge tests have data to work with
        InitialDeleteEvent = new DeleteEvent
        {
            Id = $"fixture-setup-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            Action = "delete",
            Target = new DeleteEventTarget
            {
                Repository = "hello-world",
                Tag = "v1",
                Digest = "sha256:fixture-test-digest"
            },
            Request = new DeleteEventRequest
            {
                Host = sourceRegistry
            }
        };

        InitialBackupResult = await BackupService.BackupImageAsync(InitialDeleteEvent);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
