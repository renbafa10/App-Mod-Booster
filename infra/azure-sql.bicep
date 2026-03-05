@description('Azure region for resources')
param location string = resourceGroup().location

@description('Principal ID of the managed identity to grant database access')
param managedIdentityPrincipalId string

@description('Object ID of the Entra ID administrator')
param adminObjectId string

@description('Login (UPN) of the Entra ID administrator')
param adminLogin string

@description('Name of the managed identity (used as DB user)')
param managedIdentityName string

var uniqueSuffix = uniqueString(resourceGroup().id)
var sqlServerName = 'sql-appmgmt-${uniqueSuffix}'
var databaseName = 'expenses'

resource sqlServer 'Microsoft.Sql/servers@2021-11-01' = {
  name: sqlServerName
  location: location
  properties: {
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      login: adminLogin
      principalType: 'User'
      sid: adminObjectId
      tenantId: subscription().tenantId
    }
  }
}

resource firewallAllowAzure 'Microsoft.Sql/servers/firewallRules@2021-11-01' = {
  parent: sqlServer
  name: 'AllowAllAzureIPs'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.Sql/servers/databases@2021-11-01' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {}
}

output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
