// The API on App Service, inside the network that is allowed to reach the database.
param name string
param location string
param suffix string
param identityId string
param identityClientId string
param subnetId string
param sqlServerHost string
param databaseName string
param storageAccountName string
param appInsightsConnectionString string
param webUrl string
param entraClientId string
param entraAudience string
param allowedTenants array

var databaseConnection = join(
  [
    'Server=tcp:${sqlServerHost},1433'
    'Database=${databaseName}'
    'Authentication=Active Directory Managed Identity'
    'User Id=${identityClientId}'
    'Encrypt=True'
  ],
  ';'
)

var tenantSettings = map(range(0, length(allowedTenants)), index => {
  name: 'Authentication__AllowedTenants__${index}'
  value: allowedTenants[index]
})

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${name}-plan'
  location: location
  kind: 'linux'
  sku: { name: 'B1' }
  properties: { reserved: true }
}

resource app 'Microsoft.Web/sites@2024-04-01' = {
  name: '${name}-api-${suffix}'
  location: location
  kind: 'app,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identityId}': {} }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    virtualNetworkSubnetId: subnetId
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      // The outbox is emptied by a background service, so the app has to stay awake.
      alwaysOn: true
      http20Enabled: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      healthCheckPath: '/health'
      appSettings: concat(
        [
          { name: 'ConnectionStrings__Baken', value: databaseConnection }
          { name: 'Storage__AccountName', value: storageAccountName }
          // Tells DefaultAzureCredential which identity to use.
          { name: 'AZURE_CLIENT_ID', value: identityClientId }
          { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
          { name: 'AzureAd__ClientId', value: entraClientId }
          { name: 'AzureAd__Audience', value: entraAudience }
          { name: 'Web__BaseAddress', value: webUrl }
          { name: 'Cors__AllowedOrigins__0', value: webUrl }
        ],
        tenantSettings
      )
    }
  }
}

// Deployments sign in with Entra ID, the old user name and password for publishing stay off.
resource noPublishingPassword 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2024-04-01' = {
  parent: app
  name: 'scm'
  properties: { allow: false }
}

output url string = 'https://${app.properties.defaultHostName}'
output name string = app.name
