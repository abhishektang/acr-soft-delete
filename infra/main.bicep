// ============================================================================
// ACR Soft-Delete Tool — Main Infrastructure Deployment
// ============================================================================
// Deploys: Archive ACR, Function App, App Service Plan, Storage, App Insights
// Usage:
//   az deployment group create \
//     --resource-group <rg> \
//     --template-file infra/main.bicep \
//     --parameters sourceRegistryName=myprod archiveRegistryName=myarchive

targetScope = 'resourceGroup'

// ─── Parameters ─────────────────────────────────────────────────────────────

@description('Name of the source (production) ACR to protect')
param sourceRegistryName string

@description('Name of the archive ACR for soft-deleted images')
param archiveRegistryName string

@description('Azure region for all resources')
param location string = resourceGroup().location

@description('Default retention period in days')
param retentionDays int = 30

@description('SKU for the archive registry')
@allowed(['Basic', 'Standard', 'Premium'])
param archiveRegistrySku string = 'Standard'

// ─── Modules ────────────────────────────────────────────────────────────────

module archiveRegistry 'modules/container-registry.bicep' = {
  name: 'archiveRegistry'
  params: {
    registryName: archiveRegistryName
    location: location
    sku: archiveRegistrySku
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'functionApp'
  params: {
    appName: '${archiveRegistryName}-func'
    location: location
    archiveRegistryName: archiveRegistryName
    sourceRegistryName: sourceRegistryName
    retentionDays: retentionDays
    appInsightsInstrumentationKey: monitoring.outputs.instrumentationKey
  }
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    appName: '${archiveRegistryName}-insights'
    location: location
  }
}

// ─── Outputs ────────────────────────────────────────────────────────────────

output archiveRegistryLoginServer string = archiveRegistry.outputs.loginServer
output functionAppUrl string = functionApp.outputs.functionAppUrl
output webhookUrl string = '${functionApp.outputs.functionAppUrl}/api/webhook'
