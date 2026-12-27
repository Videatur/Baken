// Azure SQL without SQL logins: only Entra ID identities can connect.
param name string
param location string
param suffix string
param adminName string
param adminClientId string
param apiSubnetId string

resource server 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: '${name}-sql-${suffix}'
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'Application'
      login: adminName
      sid: adminClientId
      tenantId: tenant().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

resource apiSubnetRule 'Microsoft.Sql/servers/virtualNetworkRules@2023-08-01-preview' = {
  parent: server
  name: 'api'
  properties: { virtualNetworkSubnetId: apiSubnetId }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: server
  name: 'Baken'
  location: location
  sku: { name: 'S0', tier: 'Standard' }
}

// NIS2 evidence has to survive a mistake: point-in-time restore for the longest period this tier has.
resource backups 'Microsoft.Sql/servers/databases/backupShortTermRetentionPolicies@2023-08-01-preview' = {
  parent: database
  name: 'default'
  properties: { retentionDays: 35 }
}

output serverName string = server.name
output serverHost string = server.properties.fullyQualifiedDomainName
output databaseName string = database.name
