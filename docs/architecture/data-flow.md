# Data Flow Specification

## Event Schemas

### ACR Webhook Delete Event Payload

When an image is deleted from an ACR registry, the webhook sends an HTTP POST
with the following payload:

```json
{
  "id": "unique-event-id",
  "timestamp": "2026-01-15T10:30:00.0000000Z",
  "action": "delete",
  "target": {
    "mediaType": "application/vnd.docker.distribution.manifest.v2+json",
    "digest": "sha256:abc123...",
    "repository": "myapp/frontend",
    "tag": "v1.2.3"
  },
  "request": {
    "id": "request-id",
    "host": "myprod.azurecr.io",
    "method": "DELETE"
  }
}
```

### Archive Image Metadata (OCI Annotations)

Archived images are stored with the following tag naming and label metadata:

**Tag Format:**
```
{repository}:{originalTag}-deleted-{yyyyMMddHHmmss}
```

**Example:**
```
myapp/frontend:v1.2.3-deleted-20260115103000
```

**Metadata (stored as manifest annotations or separate metadata blob):**
```json
{
  "softdelete.source-registry": "myprod.azurecr.io",
  "softdelete.source-repository": "myapp/frontend",
  "softdelete.original-tag": "v1.2.3",
  "softdelete.original-digest": "sha256:abc123...",
  "softdelete.deleted-at": "2026-01-15T10:30:00Z",
  "softdelete.ttl-days": "30",
  "softdelete.expires-at": "2026-02-14T10:30:00Z"
}
```

## Sequence Diagrams

### Delete → Backup Sequence

```mermaid
sequenceDiagram
    participant User
    participant ProdACR as Production ACR
    participant Webhook as ACR Webhook
    participant Func as Azure Function<br/>(WebhookHandler)
    participant ARM as Azure Resource Manager
    participant ArchACR as Archive ACR
    participant AI as App Insights

    User->>ProdACR: az acr repository delete --image myapp:v1.2.3
    ProdACR->>ProdACR: Delete manifest
    ProdACR->>Webhook: Fire delete event
    Webhook->>Func: HTTP POST /api/webhook
    Func->>Func: Validate payload & deduplicate
    Func->>ARM: POST ImportImage API<br/>(source: prodACR, target: archiveACR)
    ARM->>ProdACR: Pull image layers
    ARM->>ArchACR: Push image layers + metadata tags
    ARM-->>Func: 200 OK (import complete)
    Func->>AI: Log backup event (success)
    Func-->>Webhook: 200 OK

    Note over Func: ⚠️ Race condition: if image layers<br/>are already garbage-collected,<br/>ImportImage may fail.
```

### Timer-Based Purge Sequence

```mermaid
sequenceDiagram
    participant Timer as Timer Trigger
    participant Func as Azure Function<br/>(PurgeHandler)
    participant ArchACR as Archive ACR
    participant AI as App Insights

    Timer->>Func: Fire (CRON: 0 0 2 * * *)
    Func->>ArchACR: List all repositories
    loop For each repository
        Func->>ArchACR: List manifests with metadata
        Func->>Func: Check deleted-at + ttl-days vs now
        alt Image expired
            Func->>ArchACR: Delete manifest
            Func->>AI: Log purge (image, age, reason)
        else Image still within retention
            Func->>Func: Skip
        end
    end
    Func->>AI: Log purge summary (total purged, total retained)
```

### Restore Sequence

```mermaid
sequenceDiagram
    participant User
    participant CLI as acr-softdelete CLI
    participant ArchACR as Archive ACR
    participant ARM as Azure Resource Manager
    participant ProdACR as Production ACR

    User->>CLI: acr-softdelete restore --digest sha256:abc123
    CLI->>ArchACR: Find image by original digest
    ArchACR-->>CLI: Return image metadata
    CLI->>CLI: Confirm with user (image details)
    CLI->>ARM: POST ImportImage API<br/>(source: archiveACR, target: prodACR)
    ARM->>ArchACR: Pull image layers
    ARM->>ProdACR: Push image layers + original tag
    ARM-->>CLI: 200 OK
    CLI->>CLI: Verify image exists in ProdACR
    CLI-->>User: ✅ Restored myapp:v1.2.3 to myprod.azurecr.io
```

## Error Handling Flows

### Backup Failure Recovery

```
Event received → ImportImage fails (429/503)
  → Retry with exponential backoff (1s, 2s, 4s, 8s, 16s)
  → Max 5 retries
  → If still failing: log critical alert, store event in dead-letter queue
  → Manual intervention required
```

### Purge Partial Failure

```
Purge iterating images → Delete fails for one image
  → Log error for specific image
  → Continue processing remaining images
  → Report partial success in summary
```
