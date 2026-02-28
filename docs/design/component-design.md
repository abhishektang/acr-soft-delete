# Component Design

## 1. AcrSoftDelete.Core

The Core library contains all domain logic, service interfaces, and models.
It has **no dependency** on Azure Functions, CLI frameworks, or hosting concerns.

### 1.1 Interfaces

```
Interfaces/
├── IBackupService.cs          # Orchestrates image backup to archive
├── IRestoreService.cs         # Orchestrates image restore from archive
├── IPurgeService.cs           # Orchestrates expired image cleanup
├── IRegistryClient.cs         # Abstraction over ACR SDK operations
├── IMetadataService.cs        # Read/write archive image metadata
└── IWebhookValidator.cs       # Validates incoming webhook payloads
```

#### IBackupService
```csharp
public interface IBackupService
{
    Task<BackupResult> BackupImageAsync(DeleteEvent deleteEvent, CancellationToken ct);
}
```

#### IRestoreService
```csharp
public interface IRestoreService
{
    Task<RestoreResult> RestoreImageAsync(RestoreRequest request, CancellationToken ct);
    Task<IReadOnlyList<ArchivedImage>> ListArchivedImagesAsync(ListFilter filter, CancellationToken ct);
}
```

#### IPurgeService
```csharp
public interface IPurgeService
{
    Task<PurgeResult> PurgeExpiredImagesAsync(CancellationToken ct);
}
```

### 1.2 Models

```
Models/
├── DeleteEvent.cs             # Deserialized ACR webhook payload
├── ArchivedImage.cs           # Represents a soft-deleted image in archive
├── BackupResult.cs            # Result of a backup operation
├── RestoreResult.cs           # Result of a restore operation
├── RestoreRequest.cs          # Input for restore operation
├── PurgeResult.cs             # Summary of a purge run
├── ListFilter.cs              # Filter criteria for listing archived images
└── SoftDeleteMetadata.cs      # Metadata tags stored with archived images
```

### 1.3 Services

```
Services/
├── BackupService.cs           # Implements IBackupService
├── RestoreService.cs          # Implements IRestoreService
├── PurgeService.cs            # Implements IPurgeService
├── RegistryClient.cs          # Wraps Azure SDK calls
├── MetadataService.cs         # Manages archive image metadata
└── WebhookValidator.cs        # Validates webhook authenticity
```

### 1.4 Configuration

```
Configuration/
├── SoftDeleteOptions.cs       # POCO for appsettings binding
└── RegistryOptions.cs         # Per-registry configuration
```

#### SoftDeleteOptions
```csharp
public class SoftDeleteOptions
{
    public string ArchiveRegistryName { get; set; }
    public int DefaultRetentionDays { get; set; } = 30;
    public string PurgeCronSchedule { get; set; } = "0 0 2 * * *";
    public int MaxRetryCount { get; set; } = 5;
    public List<RegistryOptions> SourceRegistries { get; set; } = new();
}

public class RegistryOptions
{
    public string RegistryName { get; set; }
    public int? RetentionDays { get; set; }  // Override default
}
```

---

## 2. AcrSoftDelete.Functions

Azure Functions project (isolated worker model) that hosts the event-driven
handlers.

### 2.1 Handlers

```
Handlers/
├── WebhookHandler.cs          # HTTP Trigger — receives ACR delete webhooks
└── PurgeHandler.cs            # Timer Trigger — daily expired-image cleanup
```

#### WebhookHandler
```csharp
[Function("WebhookHandler")]
public async Task<HttpResponseData> Run(
    [HttpTrigger(AuthorizationLevel.Function, "post", Route = "webhook")]
    HttpRequestData req,
    CancellationToken ct)
{
    // 1. Deserialize DeleteEvent from request body
    // 2. Validate event (action == "delete", schema valid)
    // 3. Call IBackupService.BackupImageAsync(deleteEvent)
    // 4. Return 200 OK or appropriate error
}
```

#### PurgeHandler
```csharp
[Function("PurgeHandler")]
public async Task Run(
    [TimerTrigger("%PurgeCronSchedule%")]
    TimerInfo timer,
    CancellationToken ct)
{
    // 1. Call IPurgeService.PurgeExpiredImagesAsync()
    // 2. Log purge summary
}
```

### 2.2 Middleware

```
Middleware/
├── ExceptionHandlingMiddleware.cs  # Global error handling
└── CorrelationIdMiddleware.cs      # Distributed tracing
```

---

## 3. AcrSoftDelete.Cli

.NET global tool providing a command-line interface for manual operations.

### 3.1 Commands

```
Commands/
├── ListCommand.cs             # List soft-deleted images
├── RestoreCommand.cs          # Restore a specific image
├── ConfigureCommand.cs        # Set up webhook + validate permissions
└── PurgeCommand.cs            # Manually trigger purge
```

#### Command Structure (using System.CommandLine)
```
acr-softdelete
├── list       [--repository <name>] [--from <date>] [--to <date>] [--format table|json|csv]
├── restore    --digest <sha256> [--target-registry <name>] [--force]
├── configure  --source <registry> --archive <registry> [--retention-days <n>]
└── purge      [--dry-run] [--force]
```
