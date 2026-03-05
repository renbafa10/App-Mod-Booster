@description('Azure region for resources')
param location string = 'uksouth'

@description('Object ID of the Entra ID administrator for SQL Server')
param adminObjectId string

@description('Login (UPN) of the Entra ID administrator for SQL Server')
param adminLogin string

@description('Whether to deploy Azure OpenAI and AI Search resources')
param deployGenAI bool = false

module appService 'app-service.bicep' = {
  name: 'appServiceDeploy'
  params: {
    location: location
  }
}

module sql 'azure-sql.bicep' = {
  name: 'sqlDeploy'
  params: {
    location: location
    managedIdentityPrincipalId: appService.outputs.managedIdentityPrincipalId
    adminObjectId: adminObjectId
    adminLogin: adminLogin
    managedIdentityName: appService.outputs.managedIdentityName
  }
}

module genai 'genai.bicep' = if (deployGenAI) {
  name: 'genaiDeploy'
  params: {
    location: location
    managedIdentityPrincipalId: appService.outputs.managedIdentityPrincipalId
  }
}

output appServiceName string = appService.outputs.appServiceName
output appServiceUrl string = appService.outputs.appServiceUrl
output sqlServerFqdn string = sql.outputs.sqlServerFqdn
output databaseName string = sql.outputs.databaseName
output managedIdentityClientId string = appService.outputs.managedIdentityClientId
output managedIdentityPrincipalId string = appService.outputs.managedIdentityPrincipalId
output managedIdentityName string = appService.outputs.managedIdentityName
output openAIEndpoint string = deployGenAI ? genai.outputs.openAIEndpoint : ''
output openAIModelName string = deployGenAI ? genai.outputs.openAIModelName : ''
output searchEndpoint string = deployGenAI ? genai.outputs.searchEndpoint : ''
