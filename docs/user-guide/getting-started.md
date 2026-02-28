# Getting Started

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- [Azure CLI](https://docs.microsoft.com/cli/azure/install-azure-cli) (v2.50+)
- [Azure Functions Core Tools](https://docs.microsoft.com/azure/azure-functions/functions-run-local) (v4)
- An Azure subscription with:
  - A production ACR (any SKU that supports webhooks: Standard or Premium)
  - An archive ACR (Standard SKU — does **not** need geo-replication)

## Quick Setup

### 1. Clone the Repository

```bash
git clone https://github.com/abhishektanguturi/acr-soft-delete.git
cd acr-soft-delete
```

### 2. Install the CLI Tool

```bash
dotnet tool install --global AcrSoftDelete.Cli --version 0.1.0
```

Or install from source:
```bash
cd src/AcrSoftDelete.Cli
dotnet pack
dotnet tool install --global --add-source ./nupkg AcrSoftDelete.Cli
```

### 3. Configure Azure Resources

Deploy the infrastructure using Bicep:
```bash
az deployment group create \
  --resource-group my-rg \
  --template-file infra/main.bicep \
  --parameters sourceRegistryName=myprod archiveRegistryName=myarchive
```

### 4. Configure the Tool

```bash
acr-softdelete configure \
  --source myprod.azurecr.io \
  --archive myarchive.azurecr.io \
  --retention-days 30
```

### 5. Verify Setup

```bash
# List soft-deleted images (should be empty initially)
acr-softdelete list

# Check Function App health
curl https://my-func-app.azurewebsites.net/api/health
```

## Local Development

### Run the Function App Locally

```bash
cd src/AcrSoftDelete.Functions
func start
```

### Run Tests

```bash
dotnet test --verbosity normal
```

### Simulate a Webhook Event

```bash
curl -X POST http://localhost:7071/api/webhook \
  -H "Content-Type: application/json" \
  -d @samples/sample-delete-event.json
```

## Configuration Reference

See [Configuration Guide](configuration.md) for all settings.
