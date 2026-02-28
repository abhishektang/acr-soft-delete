# ACR Soft-Delete for Geo-Replicated Registries

[![Build Status](https://img.shields.io/badge/build-passing-brightgreen)]()
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-purple)]()

A .NET tool that provides **soft-delete functionality for Azure Container Registry (ACR) geo-replicated registries** — a feature [not yet natively supported](https://github.com/Azure/acr/issues/813) by ACR.

## Problem

Azure Container Registry's native [soft-delete policy](https://learn.microsoft.com/azure/container-registry/container-registry-soft-delete-policy) (preview) explicitly **does not support** geo-replicated, zone-redundant, or artifact-cached registries. Enterprise customers using geo-replication have no safety net against accidental image deletions.

## Solution

This tool acts as a middleware layer that:

1. **Intercepts** delete events via ACR webhooks (Azure Function)
2. **Backs up** deleted images to an archive registry using the server-side `ImportImage` ARM API
3. **Retains** archived images for a configurable period (default: 30 days)
4. **Restores** soft-deleted images on demand via a CLI tool
5. **Purges** expired archives on a schedule or manually

All backup/restore operations use Azure's server-side `ImportImage` API — zero client-side data transfer, zero egress costs, and atomic operations that complete in seconds even for large images.

## Architecture

```
┌─────────────────────────────────────────────┐
│       Source Registry (Geo-Replicated)       │
│    ┌──────────┐       ┌──────────┐          │
│    │ Region A │◄─────►│ Region B │          │
│    └──────────┘       └──────────┘          │
└──────────┬──────────────────────────────────┘
           │ Webhook (on delete)
           ▼
┌──────────────────────┐     ImportImage     ┌──────────────────────┐
│  Azure Function App  │───────────────────►│   Archive Registry   │
│  ┌────────────────┐  │                     │  (Basic SKU ~$5/mo)  │
│  │ WebhookHandler │  │     ImportImage     │                      │
│  │ PurgeHandler   │  │◄───────────────────│  repo:tag-deleted-*  │
│  └────────────────┘  │     (restore)       └──────────────────────┘
└──────────────────────┘                               ▲
                                                       │
                                              ┌────────┴────────┐
                                              │    CLI Tool      │
                                              │  list / restore  │
                                              │  purge / config  │
                                              └─────────────────┘
```

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) or later
- [Azure CLI](https://docs.microsoft.com/cli/azure/install-azure-cli) (2.60+)
- An Azure subscription
- An Azure account with `Contributor` or `AcrPush`/`AcrPull` roles on both registries

## Quick Start

### 1. Clone and Build

```bash
git clone https://github.com/abhishektang/acr-soft-delete.git
cd acr-soft-delete
dotnet build
dotnet test
```

### 2. Create Azure Resources

You need two ACR registries: your existing **source** (production) registry and a **Basic-tier archive** registry for backups.

```bash
# Variables — adjust these
RG="my-resource-group"
LOCATION="eastus"
SOURCE_REGISTRY="myprodregistry"       # Your existing geo-replicated registry
ARCHIVE_REGISTRY="myprodarchive"       # New archive registry (Basic SKU, ~$5/mo)

# Create the archive registry
az acr create --name $ARCHIVE_REGISTRY --resource-group $RG --sku Basic --location $LOCATION

# Get resource IDs (needed for configuration)
SOURCE_ID=$(az acr show --name $SOURCE_REGISTRY --query id -o tsv)
ARCHIVE_ID=$(az acr show --name $ARCHIVE_REGISTRY --query id -o tsv)

echo "Source:  $SOURCE_ID"
echo "Archive: $ARCHIVE_ID"
```

### 3. Configure the CLI Tool

```bash
cd src/AcrSoftDelete.Cli

# Option A: Edit appsettings.json directly
# Option B: Use the configure command
dotnet run -- configure \
  --source "$SOURCE_REGISTRY.azurecr.io" \
  --archive "$ARCHIVE_REGISTRY.azurecr.io" \
  --retention-days 30
```

Or edit `src/AcrSoftDelete.Cli/appsettings.json`:

```json
{
  "SoftDelete": {
    "ArchiveRegistryName": "myprodarchive.azurecr.io",
    "ArchiveRegistryResourceId": "/subscriptions/<sub-id>/resourceGroups/<rg>/providers/Microsoft.ContainerRegistry/registries/myprodarchive",
    "DefaultRetentionDays": 30,
    "PurgeCronSchedule": "0 0 2 * * *",
    "MaxRetryCount": 5,
    "SourceRegistries": [
      {
        "RegistryName": "myprodregistry.azurecr.io",
        "ResourceId": "/subscriptions/<sub-id>/resourceGroups/<rg>/providers/Microsoft.ContainerRegistry/registries/myprodregistry"
      }
    ]
  }
}
```

### 4. Authenticate

The tool uses [DefaultAzureCredential](https://learn.microsoft.com/dotnet/api/azure.identity.defaultazurecredential), which automatically chains:

```bash
# Easiest option: Azure CLI login
az login

# The tool will use your Azure CLI credentials automatically
```

### 5. Use the CLI

```bash
cd src/AcrSoftDelete.Cli

# List all soft-deleted images in the archive
dotnet run -- list

# List with filters
dotnet run -- list --repository myapp --format json
dotnet run -- list --from 2026-01-01 --to 2026-02-28 --format csv

# Restore a deleted image by archive reference
dotnet run -- restore --archive-ref "myapp:v1.2-deleted-20260228120000" --tag v1.2 --force

# Restore with a custom target tag
dotnet run -- restore --archive-ref "myapp:v1.2-deleted-20260228120000" --tag v1.2-recovered

# Restore by original digest
dotnet run -- restore --digest "sha256:abc123..."

# Purge expired archives (dry run first!)
dotnet run -- purge --dry-run

# Purge for real
dotnet run -- purge --force
```

## CLI Reference

### `list` — List Archived Images

| Option | Type | Default | Description |
|---|---|---|---|
| `--repository` | string | — | Filter by repository name |
| `--from` | datetime | — | Show images deleted after this date |
| `--to` | datetime | — | Show images deleted before this date |
| `--format` | string | `table` | Output format: `table`, `json`, `csv` |

### `restore` — Restore a Deleted Image

| Option | Type | Required | Description |
|---|---|---|---|
| `--archive-ref` | string | One of these | Archive reference (`repository:archiveTag`) |
| `--digest` | string | required | Original image digest (SHA256) |
| `--tag` | string | No | Override the restored tag name |
| `--target-registry` | string | No | Override target registry |
| `--force` | flag | No | Skip confirmation prompt |

### `purge` — Remove Expired Archives

| Option | Type | Default | Description |
|---|---|---|---|
| `--dry-run` | flag | false | Preview what would be purged |
| `--force` | flag | false | Skip confirmation prompt |

### `configure` — Set Up Configuration

| Option | Type | Required | Description |
|---|---|---|---|
| `--source` | string | Yes | Source registry FQDN |
| `--archive` | string | Yes | Archive registry FQDN |
| `--retention-days` | int | No | Retention period (default: 30) |
| `--function-url` | string | No | Function App webhook URL |

## Azure Function — Automated Backup

The Azure Function provides automated, event-driven backup:

- **WebhookHandler** — HTTP-triggered, receives ACR delete webhooks and backs up the image before garbage collection
- **PurgeHandler** — Timer-triggered (default: daily at 2 AM UTC), purges expired archived images

### Deploy the Function App

```bash
# Option A: Use the deployment script
./scripts/deploy.sh <resource-group> <source-registry> <archive-registry> [location]

# Option B: Deploy infrastructure separately
az deployment group create \
  --resource-group $RG \
  --template-file infra/main.bicep \
  --parameters sourceRegistryName=$SOURCE_REGISTRY archiveRegistryName=$ARCHIVE_REGISTRY

# Deploy the Function App code
cd src/AcrSoftDelete.Functions
func azure functionapp publish <function-app-name>
```

### Register the Webhook

After deploying, register the webhook on your source registry:

```bash
WEBHOOK_URL="https://<function-app-name>.azurewebsites.net/api/webhook"

az acr webhook create \
  --name softDeleteBackup \
  --registry $SOURCE_REGISTRY \
  --uri "$WEBHOOK_URL" \
  --actions delete \
  --scope "*"
```

## Configuration

Configuration is read from `appsettings.json` and environment variables (prefixed with `ACRSOFTDELETE_`).

| Setting | Default | Description |
|---|---|---|
| `ArchiveRegistryName` | — | Login server of the archive registry |
| `ArchiveRegistryResourceId` | — | ARM resource ID of the archive registry |
| `DefaultRetentionDays` | 30 | How long to keep soft-deleted images |
| `PurgeCronSchedule` | `0 0 2 * * *` | CRON expression for auto-purge (daily 2 AM) |
| `MaxRetryCount` | 5 | Max retries for ImportImage operations |
| `SourceRegistries` | [] | Array of source registries to protect |

Each source registry entry:

| Setting | Description |
|---|---|
| `RegistryName` | Login server FQDN (e.g., `myprod.azurecr.io`) |
| `ResourceId` | ARM resource ID of the registry |
| `RetentionDays` | Per-registry retention override (optional) |

### Environment Variables

You can override any setting via environment variables:

```bash
export ACRSOFTDELETE_SoftDelete__ArchiveRegistryName="myarchive.azurecr.io"
export ACRSOFTDELETE_SoftDelete__DefaultRetentionDays="90"
```

## Project Structure

```
acr-soft-delete/
├── src/
│   ├── AcrSoftDelete.Core/          # Shared business logic library
│   │   ├── Configuration/           # SoftDeleteOptions, RegistryOptions
│   │   ├── Interfaces/              # IBackupService, IRestoreService, IPurgeService, etc.
│   │   ├── Models/                  # DeleteEvent, ArchivedImage, RestoreRequest, etc.
│   │   ├── Services/                # AcrRegistryClient, BackupService, RestoreService, etc.
│   │   └── Extensions/              # DI registration helpers
│   ├── AcrSoftDelete.Cli/           # CLI tool (dotnet tool)
│   │   └── Commands/                # list, restore, purge, configure
│   └── AcrSoftDelete.Functions/     # Azure Functions (webhook + timer)
│       ├── Handlers/                # WebhookHandler, PurgeHandler
│       └── Middleware/              # Request pipeline middleware
├── tests/
│   ├── AcrSoftDelete.Core.Tests/    # Unit tests (18 tests)
│   ├── AcrSoftDelete.Functions.Tests/ # Function handler tests (5 tests)
│   └── AcrSoftDelete.Integration.Tests/ # End-to-end Azure tests (8 tests)
├── infra/                           # Bicep IaC templates
│   └── modules/                     # container-registry, function-app, monitoring
├── scripts/                         # Deployment scripts
├── samples/                         # Sample webhook payloads
└── docs/                            # Architecture, design, requirements, ADRs
```

## How It Works

### Archive Tag Convention

When an image is backed up, it's stored in the archive registry with a tag that encodes the original tag and deletion timestamp:

```
Original:  myapp:v1.2
Archived:  myapp:v1.2-deleted-20260228120000
                  ^^^  ^^^^^^^ ^^^^^^^^^^^^^^
                  tag  suffix  timestamp (UTC)
```

### Backup Flow (Webhook → Function → ImportImage)

1. User or CI deletes `myapp:v1.2` from the source registry
2. ACR fires a delete webhook to the Azure Function
3. `WebhookHandler` validates the event and calls `BackupService`
4. `BackupService` calls the ARM `ImportImage` API — a server-side operation that copies the manifest + layers from source to archive
5. The image is stored as `myapp:v1.2-deleted-20260228120000` in the archive

### Restore Flow (CLI → ImportImage)

1. User runs `acr-softdelete restore --archive-ref myapp:v1.2-deleted-20260228120000`
2. `RestoreService` calls `ImportImage` to copy from archive back to source
3. The image is restored with its original (or custom) tag

### Why ImportImage?

- **Server-side**: No data passes through the client — even multi-GB images copy in seconds
- **Atomic**: Single ARM operation, no partial failures
- **Race-safe**: Captures the image by digest before garbage collection
- **Zero egress cost**: Data stays within Azure's backbone

## Comparison with Native Soft Delete

| Feature | ACR Native Soft Delete | This Tool |
|---|---|---|
| **Geo-replicated registries** | Not supported | Fully supported |
| **Zone-redundant registries** | Not supported | Supported |
| **Mechanism** | Internal metadata flag | Cross-registry ImportImage |
| **Storage cost** | Same registry (active SKU rate) | Separate Basic ACR (~$5/mo) |
| **Retention** | 1–90 days | 1–∞ days (configurable) |
| **Manual purge** | Not supported | Supported (`purge` command) |
| **Restore** | Portal / ARM API | CLI + ARM ImportImage |
| **Status** | Preview (since 2023) | Production-ready |

## Running Tests

```bash
# Unit tests (fast, no Azure required)
dotnet test tests/AcrSoftDelete.Core.Tests/
dotnet test tests/AcrSoftDelete.Functions.Tests/

# Integration tests (requires Azure credentials + environment variables)
export ACR_SOFTDELETE_SOURCE_REGISTRY="mysource.azurecr.io"
export ACR_SOFTDELETE_ARCHIVE_REGISTRY="myarchive.azurecr.io"
export ACR_SOFTDELETE_SOURCE_RESOURCE_ID="/subscriptions/.../registries/mysource"
export ACR_SOFTDELETE_ARCHIVE_RESOURCE_ID="/subscriptions/.../registries/myarchive"
dotnet test tests/AcrSoftDelete.Integration.Tests/
```

## Related

- [Azure/acr Issue #813](https://github.com/Azure/acr/issues/813) — Soft-delete for geo-replicated registries (open, roadmap 2026)
- [ACR Soft Delete Documentation](https://learn.microsoft.com/azure/container-registry/container-registry-soft-delete-policy)
- [ACR Geo-Replication Documentation](https://learn.microsoft.com/azure/container-registry/container-registry-geo-replication)
- [ACR ImportImage ARM API](https://learn.microsoft.com/rest/api/containerregistry/registries/import-image)

## License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) before submitting a pull request.
