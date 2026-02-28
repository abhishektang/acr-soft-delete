# CLI Command Reference

## Global Options

| Option | Description |
|--------|-------------|
| `--archive <registry>` | Override the default archive registry FQDN |
| `--verbose` | Enable verbose output |
| `--output <format>` | Output format: `table` (default), `json`, `csv` |
| `--version` | Display version information |
| `--help` | Display help |

---

## `acr-softdelete list`

List all soft-deleted images in the archive registry.

### Usage
```bash
acr-softdelete list [options]
```

### Options
| Option | Description | Default |
|--------|-------------|---------|
| `--repository <name>` | Filter by repository name | All |
| `--from <date>` | Show images deleted after this date (ISO 8601) | None |
| `--to <date>` | Show images deleted before this date (ISO 8601) | None |
| `--source-registry <name>` | Filter by source registry | All |
| `--format <type>` | Output: `table`, `json`, `csv` | `table` |

### Example
```bash
acr-softdelete list --repository myapp/frontend --from 2026-01-01 --format json
```

---

## `acr-softdelete restore`

Restore a soft-deleted image from the archive back to a production registry.

### Usage
```bash
acr-softdelete restore --digest <sha256> [options]
```

### Options
| Option | Description | Required |
|--------|-------------|----------|
| `--digest <sha256>` | Original digest of the image to restore | Yes |
| `--target-registry <name>` | Override target registry (default: original source) | No |
| `--tag <name>` | Override restored tag name | No |
| `--force` | Skip confirmation prompt | No |

### Example
```bash
acr-softdelete restore --digest sha256:abc123... --force
```

---

## `acr-softdelete configure`

Configure webhook integration and retention policies.

### Usage
```bash
acr-softdelete configure --source <registry> --archive <registry> [options]
```

### Options
| Option | Description | Required |
|--------|-------------|----------|
| `--source <registry>` | Source registry FQDN | Yes |
| `--archive <registry>` | Archive registry FQDN | Yes |
| `--retention-days <n>` | Retention period in days | No (default: 30) |
| `--function-url <url>` | Function App webhook URL | No (auto-detect) |

---

## `acr-softdelete purge`

Manually trigger a purge of expired archived images.

### Usage
```bash
acr-softdelete purge [options]
```

### Options
| Option | Description |
|--------|-------------|
| `--dry-run` | Show what would be purged without deleting |
| `--force` | Skip confirmation prompt |
