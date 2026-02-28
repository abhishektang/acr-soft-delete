# ADR-002: Trash Can Registry Pattern

## Status
**Accepted** — 2026-01-01

## Context
Azure Container Registry does not support soft-delete for geo-replicated
registries (Azure/acr#813). We need a workaround pattern that provides
similar functionality without requiring changes to the ACR service.

## Options Considered

### Option A: Pre-Delete Wrapping
Wrap all delete operations through a CLI that copies the image before deleting.
- Pro: Guarantees backup exists before deletion
- Con: Requires all users to change their workflow; `az acr` native commands bypass it

### Option B: Webhook + ImportImage (Selected)
Listen for ACR delete webhooks and copy the image to an archive registry.
- Pro: Non-invasive; works with existing `az acr` commands
- Con: Race condition — image may be garbage-collected before ImportImage completes

### Option C: Scheduled Full-Registry Diff
Periodically snapshot the registry state and detect deletions by diff.
- Pro: No webhook required
- Con: High latency; misses deletions between snapshots; expensive

## Decision
Option B — Webhook + ImportImage ("Trash Can" Registry Pattern).

The race condition risk is acceptable because:
1. ACR webhook fires immediately on `delete` action
2. ImportImage operates at the ARM level (not layer-by-layer pull/push)
3. Garbage collection is not instantaneous — there is a window
4. For maximum safety, users can also use the CLI wrapper (Option A) as a belt-and-suspenders approach

## Consequences
- Must handle ImportImage failures gracefully (retry, dead-letter)
- Must document the race condition risk clearly
- CLI wrapper can be offered as an optional safety layer
