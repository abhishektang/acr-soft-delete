# Functional Requirements

## FR-1: Capture Image Delete Events

**Priority:** P0 — Must Have

**Description:**
The system shall capture image and manifest delete events from geo-replicated
Azure Container Registries via ACR webhooks.

**Acceptance Criteria:**
- [ ] Webhook endpoint receives ACR delete event payloads
- [ ] Events are validated for authenticity and correct schema
- [ ] Duplicate events are handled idempotently
- [ ] Failed event processing is retried with exponential backoff

---

## FR-2: Backup Deleted Images to Archive Registry

**Priority:** P0 — Must Have

**Description:**
Upon receiving a delete event, the system shall copy the deleted image to a
designated archive registry using the Azure ImportImage API before the image
data is permanently removed.

**Acceptance Criteria:**
- [ ] Image is copied to archive registry within 60 seconds of event receipt
- [ ] Both tagged and untagged manifests are backed up
- [ ] Multi-architecture manifests are preserved
- [ ] Backup failures are logged and alerted

---

## FR-3: Tag Archived Images with Metadata

**Priority:** P0 — Must Have

**Description:**
Archived images shall be tagged with metadata that records the deletion context,
enabling later lookup and retention management.

**Metadata Tags:**
- `deleted-at`: ISO 8601 timestamp of deletion
- `source-registry`: FQDN of the originating registry
- `source-repository`: Original repository name
- `original-tag`: Original image tag (if tagged)
- `original-digest`: SHA256 manifest digest
- `ttl-days`: Configured retention period at time of deletion

**Acceptance Criteria:**
- [ ] All metadata fields are populated on archived images
- [ ] Tag naming follows convention: `{repo}:{originalTag}-deleted-{yyyyMMddHHmmss}`
- [ ] Metadata is queryable via CLI list command

---

## FR-4: Auto-Purge Expired Archives

**Priority:** P0 — Must Have

**Description:**
A scheduled process shall permanently delete archived images that have exceeded
their configured retention period.

**Acceptance Criteria:**
- [ ] Purge job runs on a configurable schedule (default: daily at 02:00 UTC)
- [ ] Only images past their retention period are deleted
- [ ] Purge operations are logged with image details
- [ ] Purge job is idempotent and handles partial failures

---

## FR-5: Restore Soft-Deleted Images

**Priority:** P0 — Must Have

**Description:**
Users shall be able to restore a soft-deleted image from the archive back to the
original (or specified) production registry via a CLI command.

**Acceptance Criteria:**
- [ ] `acr-softdelete restore` copies image back to production registry
- [ ] Original tags are restored
- [ ] User can specify a different target registry
- [ ] Restore operation provides progress feedback

---

## FR-6: List Soft-Deleted Images

**Priority:** P1 — Should Have

**Description:**
Users shall be able to list all soft-deleted images currently in the archive,
with filtering and sorting capabilities.

**Acceptance Criteria:**
- [ ] `acr-softdelete list` displays all archived images
- [ ] Output includes: repository, tag, digest, deleted-at, expires-at
- [ ] Supports filtering by repository, date range
- [ ] Supports output formats: table, json, csv

---

## FR-7: Multi-Registry Support

**Priority:** P1 — Should Have

**Description:**
The system shall support capturing delete events from multiple geo-replicated
source registries, all backing up to a single archive registry.

**Acceptance Criteria:**
- [ ] Configuration supports multiple source registry entries
- [ ] Each source registry can have independent retention policies
- [ ] Webhook registration is automated per source registry

---

## FR-8: Health Check and Monitoring

**Priority:** P2 — Nice to Have

**Description:**
The system shall expose a health check endpoint and emit telemetry for
operational monitoring.

**Acceptance Criteria:**
- [ ] `/api/health` endpoint returns system status
- [ ] Metrics emitted: backup count, failure count, purge count, latency
- [ ] Integration with Azure Application Insights
