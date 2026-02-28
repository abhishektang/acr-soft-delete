#!/bin/bash
# ============================================================================
# Deploy ACR Soft-Delete Infrastructure
# ============================================================================
# Usage: ./scripts/deploy.sh <resource-group> <source-registry> <archive-registry>

set -euo pipefail

RESOURCE_GROUP="${1:?Usage: deploy.sh <resource-group> <source-registry> <archive-registry>}"
SOURCE_REGISTRY="${2:?Source registry name required}"
ARCHIVE_REGISTRY="${3:?Archive registry name required}"
LOCATION="${4:-eastus}"

echo "🚀 Deploying ACR Soft-Delete Infrastructure"
echo "   Resource Group:    $RESOURCE_GROUP"
echo "   Source Registry:   $SOURCE_REGISTRY"
echo "   Archive Registry:  $ARCHIVE_REGISTRY"
echo "   Location:          $LOCATION"
echo ""

# Create resource group if it doesn't exist
az group create \
  --name "$RESOURCE_GROUP" \
  --location "$LOCATION" \
  --output none

# Deploy infrastructure
az deployment group create \
  --resource-group "$RESOURCE_GROUP" \
  --template-file infra/main.bicep \
  --parameters \
    sourceRegistryName="$SOURCE_REGISTRY" \
    archiveRegistryName="$ARCHIVE_REGISTRY" \
    location="$LOCATION" \
  --output table

echo ""
echo "✅ Infrastructure deployed successfully!"
echo ""

# Get outputs
WEBHOOK_URL=$(az deployment group show \
  --resource-group "$RESOURCE_GROUP" \
  --name main \
  --query 'properties.outputs.webhookUrl.value' \
  --output tsv)

echo "📋 Next steps:"
echo "   1. Deploy the Function App code"
echo "   2. Configure the webhook on your source registry:"
echo "      az acr webhook create \\"
echo "        --registry $SOURCE_REGISTRY \\"
echo "        --name softdelete \\"
echo "        --uri $WEBHOOK_URL \\"
echo "        --actions delete"
