@description('Azure region for all resources')
param location string = 'uksouth'

@description('Entra ID admin login (UPN)')
param adminLogin string

@description('Entra ID admin object ID (GUID)')
param adminObjectId string

@description('Set to true to deploy Azure OpenAI and AI Search')
param deployGenAI bool = false

var prefix      = 'expensemgmt'
var uniqueSuffix = uniqueString(resourceGroup().id)

// ---- Modules ----------------------------------------------------------------

module appService 'app-service.bicep' = {
  name: 'appService'
  params: {
    location:    location
    prefix:      prefix
    uniqueSuffix: uniqueSuffix
  }
}

module azureSql 'azure-sql.bicep' = {
  name: 'azureSql'
  params: {
    location:                  location
    prefix:                    prefix
    uniqueSuffix:              uniqueSuffix
    adminLogin:                adminLogin
    adminObjectId:             adminObjectId
    managedIdentityPrincipalId: appService.outputs.managedIdentityPrincipalId
  }
}

module genai 'genai.bicep' = if (deployGenAI) {
  name: 'genai'
  params: {
    uniqueSuffix:              toLower(uniqueSuffix)
    managedIdentityPrincipalId: appService.outputs.managedIdentityPrincipalId
  }
}

// ---- Outputs ----------------------------------------------------------------

output appServiceUrl               string = appService.outputs.appServiceUrl
output sqlServerFqdn               string = azureSql.outputs.sqlServerFqdn
output databaseName                string = azureSql.outputs.databaseName
output managedIdentityClientId     string = appService.outputs.managedIdentityClientId
output managedIdentityPrincipalId  string = appService.outputs.managedIdentityPrincipalId
output managedIdentityName         string = appService.outputs.managedIdentityName
output appServiceName              string = appService.outputs.appServiceName
output openAIEndpoint              string = deployGenAI ? genai.outputs.openAIEndpoint  : ''
output openAIModelName             string = deployGenAI ? genai.outputs.openAIModelName : ''
output searchEndpoint              string = deployGenAI ? genai.outputs.searchEndpoint  : ''
