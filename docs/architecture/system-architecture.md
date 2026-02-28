# System Architecture

## Overview

The ACR Soft-Delete Tool implements a **"Trash Can" Registry Pattern** that
provides soft-delete behavior for Azure Container Registries that use
geo-replication — a scenario where the built-in ACR soft-delete feature is
currently unavailable (see [Azure/acr#813](https://github.com/Azure/acr/issues/813)).

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Azure Subscription                          │
│                                                                     │
│  ┌──────────────────────┐       Webhook (delete)                   │
│  │  Production ACR      │─────────────────────┐                    │
│  │  (geo-replicated)    │                     │                    │
│  │                      │                     ▼                    │
│  │  myprod.azurecr.io   │          ┌─────────────────────┐        │
│  └──────────────────────┘          │  Azure Function App  │        │
│                                    │  (Isolated Worker)   │        │
│                                    │                      │        │
│                                    │  ┌────────────────┐  │        │
│                                    │  │ WebhookHandler │  │        │
│                                    │  │ (HTTP Trigger) │  │        │
│                                    │  └───────┬────────┘  │        │
│                                    │          │           │        │
│                                    │  ┌───────▼────────┐  │        │
│                                    │  │ PurgeHandler   │  │        │
│                                    │  │ (Timer Trigger)│  │        │
│                                    │  └───────┬────────┘  │        │
│                                    └──────────┼───────────┘        │
│                                               │                    │
│                                    ImportImage API                  │
│                                               │                    │
│                                    ┌──────────▼───────────┐        │
│                                    │  Archive ACR          │        │
│                                    │  (single-region)      │        │
│                                    │                       │        │
│                                    │  myarchive.azurecr.io │        │
│                                    └───────────────────────┘        │
│                                               ▲                    │
│                                               │                    │
│                                    Restore (ImportImage)            │
│                                               │                    │
│                                    ┌──────────┴───────────┐        │
│                                    │  CLI Tool             │        │
│                                    │  acr-softdelete       │        │
│                                    │                       │        │
│                                    │  Commands:            │        │
│                                    │   - list              │        │
│                                    │   - restore           │        │
│                                    │   - configure         │        │
│                                    │   - purge             │        │
│                                    └───────────────────────┘        │
│                                                                     │
│  ┌───────────────────────┐                                         │
│  │  Application Insights  │  ◄── Telemetry from all components     │
│  └───────────────────────┘                                         │
└─────────────────────────────────────────────────────────────────────┘
```

## Component Responsibilities

### 1. Production ACR (Source)
- The existing geo-replicated registry that users want to protect
- Configured with a webhook to fire on `delete` actions
- No code changes required; webhook is the integration point

### 2. Azure Function App (Event Processor)
- **WebhookHandler** (HTTP Trigger): Receives delete events, validates payload,
  and initiates backup to archive registry
- **PurgeHandler** (Timer Trigger): Runs on schedule to permanently delete
  archived images past their retention period
- Runs on Consumption or Premium plan
- Uses Managed Identity for authentication to both registries

### 3. Archive ACR (Trash Can)
- Single-region (non-geo-replicated) Standard SKU registry
- Stores soft-deleted images with metadata tags
- Naming convention: `{repo}:{originalTag}-deleted-{yyyyMMddHHmmss}`
- Can serve multiple source registries

### 4. CLI Tool
- Cross-platform .NET global tool
- Commands: `list`, `restore`, `configure`, `purge`
- Authenticates via `DefaultAzureCredential`

### 5. Application Insights
- Centralized telemetry for all components
- Tracks: backup latency, failure rates, purge counts, restore operations

## Data Flow

### Delete → Backup Flow
```
User deletes image → ACR webhook fires → Function receives POST
→ Validates event → Calls ARM ImportImage API → Image copied to archive
→ Tags image with metadata → Logs to App Insights
```

### Purge Flow
```
Timer fires → Function queries archive registry → Filters by retention
→ Deletes expired manifests → Logs purge results
```

### Restore Flow
```
User runs CLI restore → CLI reads archive metadata → Calls ImportImage API
→ Image copied to production registry → Verifies restoration → Logs result
```

## Technology Stack

| Layer | Technology | Justification |
|-------|-----------|---------------|
| Runtime | .NET 8 LTS | Long-term support, excellent Azure SDK integration |
| Serverless | Azure Functions v4 (isolated) | Event-driven, cost-efficient, Managed Identity |
| Management SDK | Azure.ResourceManager.ContainerRegistry | ImportImage, webhook management |
| Data SDK | Azure.Containers.ContainerRegistry | Repository/manifest enumeration |
| Auth | Azure.Identity (DefaultAzureCredential) | Managed Identity in prod, CLI creds in dev |
| IaC | Bicep | Native Azure, declarative, type-safe |
| CI/CD | GitHub Actions | Source is on GitHub, native integration |
| Testing | xUnit + Moq + FluentAssertions | Industry standard for .NET |
| Monitoring | Application Insights | Native Azure telemetry |

## Security Model

```
Production ACR ──(AcrPull)──► Function App Managed Identity
Archive ACR ────(AcrPush)──► Function App Managed Identity
Archive ACR ────(AcrPull)──► CLI (DefaultAzureCredential)
Production ACR ──(AcrPush)──► CLI (DefaultAzureCredential)  [restore only]
```

- No stored credentials; all auth via Azure AD / Managed Identity
- Function App uses System-Assigned Managed Identity
- CLI uses `DefaultAzureCredential` chain (Managed Identity → Azure CLI → VS Code)
