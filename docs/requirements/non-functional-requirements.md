# Non-Functional Requirements

## NFR-1: Performance

| Metric | Target |
|--------|--------|
| Backup latency (webhook → archive complete) | < 60 seconds for images up to 1 GB |
| Purge job duration | < 30 minutes for up to 10,000 archived images |
| CLI response time (list command) | < 5 seconds for up to 1,000 results |
| Webhook endpoint response | < 500ms acknowledgment |

---

## NFR-2: Scalability

- Support registries with up to 50,000 repositories
- Handle up to 100 concurrent delete events
- Archive registry storage up to 500 GB
- Support up to 10 source registries simultaneously

---

## NFR-3: Reliability

- Webhook processing: at-least-once delivery (idempotent handlers)
- Backup success rate: > 99.5%
- Zero data loss for captured delete events
- Graceful degradation if archive registry is temporarily unavailable

---

## NFR-4: Security

- Authentication via Azure Managed Identity (no stored credentials)
- RBAC: Function App needs `AcrPush` on archive, `AcrPull` on production
- All communication over HTTPS/TLS 1.2+
- No sensitive data in logs (mask digests, registry names in telemetry)
- Webhook payload validation (custom headers or IP filtering)

---

## NFR-5: Observability

- Structured logging via `ILogger<T>` + Application Insights
- Distributed tracing across webhook → backup → archive operations
- Alerting on: backup failures, purge failures, high latency
- Dashboard for operational visibility

---

## NFR-6: Maintainability

- Code coverage target: > 80% for Core library
- XML documentation on all public APIs
- Follows .NET coding conventions
- Dependency injection for all services
- Modular architecture (Core, Functions, CLI are independent)

---

## NFR-7: Compatibility

- .NET 8.0 LTS or later
- Azure Functions v4 (isolated worker model)
- Azure SDK packages: latest stable versions
- Cross-platform CLI (Windows, macOS, Linux)
