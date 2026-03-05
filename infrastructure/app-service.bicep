@description('Azure region')
param location string

@description('Resource name prefix')
param prefix string

@description('Unique suffix from uniqueString(resourceGroup().id)')
param uniqueSuffix string

// ---- User-Assigned Managed Identity -----------------------------------------

resource managedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name:     'mid-${prefix}-${uniqueSuffix}'
  location: location
}

// ---- App Service Plan -------------------------------------------------------

resource appServicePlan 'Microsoft.Web/serverfarms@2022-09-01' = {
  name:     'plan-${prefix}-${uniqueSuffix}'
  location: location
  sku: {
    name:     'S1'
    tier:     'Standard'
    capacity: 1
  }
  properties: {}
}

// ---- App Service ------------------------------------------------------------

resource appService 'Microsoft.Web/sites@2022-09-01' = {
  name:     'app-${prefix}-${uniqueSuffix}'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${managedIdentity.id}': {}
    }
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly:    true
    siteConfig: {
      netFrameworkVersion: 'v8.0'
      appSettings: [
        {
          name:  'WEBSITE_RUN_FROM_PACKAGE'
          value: '1'
        }
        {
          name:  'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name:  'AZURE_CLIENT_ID'
          value: managedIdentity.properties.clientId
        }
      ]
    }
  }
}

// ---- Outputs ----------------------------------------------------------------

output appServiceUrl               string = 'https://${appService.properties.defaultHostName}'
output managedIdentityClientId     string = managedIdentity.properties.clientId
output managedIdentityPrincipalId  string = managedIdentity.properties.principalId
output managedIdentityName         string = managedIdentity.name
output appServiceName              string = appService.name
