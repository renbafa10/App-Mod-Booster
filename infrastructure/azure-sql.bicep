@description('Azure region')
param location string

@description('Resource name prefix')
param prefix string

@description('Unique suffix from uniqueString(resourceGroup().id)')
param uniqueSuffix string

@description('Entra ID admin login (UPN)')
param adminLogin string

@description('Entra ID admin object ID (GUID)')
param adminObjectId string

@description('Principal ID of the app managed identity (granted db roles)')
param managedIdentityPrincipalId string

// ---- SQL Server -------------------------------------------------------------

resource sqlServer 'Microsoft.Sql/servers@2021-11-01' = {
  name:     'sql-${prefix}-${uniqueSuffix}'
  location: location
  properties: {
    administrators: {
      administratorType:         'ActiveDirectory'
      principalType:             'User'
      login:                     adminLogin
      sid:                       adminObjectId
      tenantId:                  subscription().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

// ---- Entra ID only auth policy ----------------------------------------------

resource aadOnlyAuth 'Microsoft.Sql/servers/azureADOnlyAuthentications@2021-11-01' = {
  parent: sqlServer
  name:   'Default'
  properties: {
    azureADOnlyAuthentication: true
  }
}

// ---- Database ---------------------------------------------------------------

resource database 'Microsoft.Sql/servers/databases@2021-11-01' = {
  parent:   sqlServer
  name:     'ExpenseDB'
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {}
}

// ---- Firewall rules ---------------------------------------------------------

resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2021-11-01' = {
  parent:  sqlServer
  name:    'AllowAllAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress:   '0.0.0.0'
  }
}

// ---- Outputs ----------------------------------------------------------------

output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName  string = database.name
output sqlServerName string = sqlServer.name
