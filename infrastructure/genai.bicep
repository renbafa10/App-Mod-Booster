// GenAI resources are deployed to swedencentral for GPT-4o availability
var genaiLocation = 'swedencentral'

@description('Lowercase unique suffix')
param uniqueSuffix string

@description('Principal ID of the app managed identity for role assignments')
param managedIdentityPrincipalId string

// ---- Azure OpenAI -----------------------------------------------------------

resource openAI 'Microsoft.CognitiveServices/accounts@2023-05-01' = {
  name:     'aoai-${uniqueSuffix}'
  location: genaiLocation
  kind:     'OpenAI'
  sku: {
    name: 'S0'
  }
  properties: {
    publicNetworkAccess: 'Enabled'
    customSubDomainName: 'aoai-${uniqueSuffix}'
  }
}

resource gpt4oDeployment 'Microsoft.CognitiveServices/accounts/deployments@2023-05-01' = {
  parent: openAI
  name:   'gpt-4o'
  sku: {
    name:     'Standard'
    capacity: 8
  }
  properties: {
    model: {
      format:  'OpenAI'
      name:    'gpt-4o'
      version: '2024-08-06'
    }
  }
}

// ---- AI Search --------------------------------------------------------------

resource aiSearch 'Microsoft.Search/searchServices@2022-09-01' = {
  name:     'search-${uniqueSuffix}'
  location: 'uksouth'
  sku: {
    name: 'standard'
  }
  properties: {
    replicaCount:   1
    partitionCount: 1
  }
}

// ---- Role: Cognitive Services OpenAI User -----------------------------------
// Role definition ID: 5e0bd9bd-7b93-4f28-af87-19fc36ad61bd

resource openAIUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name:  guid(openAI.id, managedIdentityPrincipalId, '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd')
  scope: openAI
  properties: {
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
    )
    principalId:   managedIdentityPrincipalId
    principalType: 'ServicePrincipal'
  }
}

// ---- Outputs ----------------------------------------------------------------

output openAIEndpoint  string = openAI.properties.endpoint
output openAIModelName string = gpt4oDeployment.name
output searchEndpoint  string = 'https://${aiSearch.name}.search.windows.net'
output openAIName      string = openAI.name
