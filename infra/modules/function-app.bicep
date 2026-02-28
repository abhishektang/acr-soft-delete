// ============================================================================
// Azure Function App Module (Isolated Worker)
// ============================================================================

@description('Name of the function app')
param appName string

@description('Azure region')
param location string

@description('Archive registry name')
param archiveRegistryName string

@description('Source registry name')
param sourceRegistryName string

@description('Retention days')
param retentionDays int

@description('App Insights instrumentation key')
param appInsightsInstrumentationKey string

// Storage Account for Function App
resource storageAccount 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: replace('${appName}st', '-', '')
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
}

// App Service Plan (Consumption)
resource appServicePlan 'Microsoft.Web/serverfarms@2023-01-01' = {
  name: '${appName}-plan'
  location: location
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
  }
  properties: {
    reserved: false
  }
}

// Function App
resource functionApp 'Microsoft.Web/sites@2023-01-01' = {
  name: appName
  location: location
  kind: 'functionapp'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    siteConfig: {
      appSettings: [
        { name: 'AzureWebJobsStorage', value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount.listKeys().keys[0].value}' }
        { name: 'FUNCTIONS_EXTENSION_VERSION', value: '~4' }
        { name: 'FUNCTIONS_WORKER_RUNTIME', value: 'dotnet-isolated' }
        { name: 'APPINSIGHTS_INSTRUMENTATIONKEY', value: appInsightsInstrumentationKey }
        { name: 'SoftDelete__ArchiveRegistryName', value: '${archiveRegistryName}.azurecr.io' }
        { name: 'SoftDelete__DefaultRetentionDays', value: string(retentionDays) }
        { name: 'SoftDelete__SourceRegistries__0__RegistryName', value: '${sourceRegistryName}.azurecr.io' }
      ]
      netFrameworkVersion: 'v8.0'
      use32BitWorkerProcess: false
    }
  }
}

output functionAppUrl string = 'https://${functionApp.properties.defaultHostName}'
output principalId string = functionApp.identity.principalId
