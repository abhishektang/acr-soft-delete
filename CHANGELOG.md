# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-02-28

### Added
- **Core library** — `BackupService`, `RestoreService`, `PurgeService`, `MetadataService` with full DI support
- **ACR Registry Client** — `AcrRegistryClient` wrapping ARM `ImportImage`, `ListRepositories`, `ListTags`, `DeleteManifest` APIs
- **CLI tool** — `list`, `restore`, `purge`, `configure` commands with table/JSON/CSV output
- **Azure Functions** — `WebhookHandler` (HTTP-triggered delete event backup) and `PurgeHandler` (timer-triggered expiry cleanup)
- **Geo-replication support** — tested end-to-end with Premium SKU geo-replicated registries across regions
- **Cross-registry auth** — ARM resource ID-based authentication for private-to-private registry ImportImage
- **Archive tag convention** — `{tag}-deleted-{yyyyMMddHHmmss}` encoding with configurable retention
- **Restore by archive reference** — `--archive-ref` option for direct restore without requiring original digest
- **Infrastructure as Code** — Bicep templates for archive registry, Function App, and monitoring
- **Deployment script** — `deploy.sh` for one-command infrastructure provisioning
- **Unit tests** — 18 Core tests + 5 Function handler tests
- **Integration tests** — 8 end-to-end tests against live Azure ACR
- **Documentation** — architecture, design, requirements, ADRs, and user guide
