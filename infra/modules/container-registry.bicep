// ============================================================================
// Azure Container Registry Module
// ============================================================================

@description('Name of the container registry')
param registryName string

@description('Azure region')
param location string

@description('Registry SKU')
@allowed(['Basic', 'Standard', 'Premium'])
param sku string = 'Standard'

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: registryName
  location: location
  sku: {
    name: sku
  }
  properties: {
    adminUserEnabled: false
    policies: {
      retentionPolicy: {
        status: 'disabled'  // We manage retention ourselves
      }
    }
  }
}

output registryId string = registry.id
output loginServer string = registry.properties.loginServer
