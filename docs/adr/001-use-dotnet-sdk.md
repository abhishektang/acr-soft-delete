# ADR-001: Use .NET 8 and Azure SDK for Implementation

## Status
**Accepted** — 2026-01-01

## Context
We need to build a tool that interacts heavily with the Azure Container Registry
management plane (ImportImage API) and data plane (listing repositories/manifests).
The tool consists of an event-driven serverless function and a CLI. We need to
choose a language and SDK.

## Decision
Use .NET 8 LTS with the official Azure SDK for .NET:
- `Azure.ResourceManager.ContainerRegistry` (management plane)
- `Azure.Containers.ContainerRegistry` (data plane)
- `Azure.Identity` (authentication)

## Consequences
### Positive
- First-class Azure SDK support with latest API version (2025-11-01)
- Azure Functions isolated worker model is mature on .NET 8
- Strong typing, excellent IDE support, good test ecosystem
- `DefaultAzureCredential` provides seamless local-to-prod auth

### Negative
- Team must be proficient in C#/.NET
- Slightly larger cold-start in Azure Functions vs Node.js
- Cross-platform CLI requires .NET runtime (mitigated by single-file publish)
