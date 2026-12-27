// Azure deployment of Baken:
//   App Service (API), Azure SQL, Storage (evidence, ledger digests, queue), Functions (Flex Consumption),
//   Communication Services (e-mail), Static Web Apps and Application Insights.
// There is no password or key anywhere: every connection uses a managed identity.
// Deploy with:
//   az deployment group create -g rg-baken -p infra/main.bicepparam
targetScope = 'resourceGroup'

@description('Short name used as prefix for every resource.')
param name string = 'baken'

@description('West Europe (Amsterdam) keeps the data in the EU and close to Belgian customers.')
param location string = resourceGroup().location

@description('Application (client) id of the Baken API app registration in Entra ID.')
param entraClientId string

@description('Audience of the access tokens, usually api://<client id>.')
param entraAudience string

@description('Entra ID directory ids of the companies that are customers. Nobody else can sign in.')
param allowedTenants array = []

@description('Display name of the service principal that administers the SQL server.')
param sqlAdminName string

@description('Application (client) id of that service principal.')
param sqlAdminClientId string

var suffix = take(uniqueString(resourceGroup().id), 6)

module identity 'modules/identity.bicep' = {
  name: 'identity'
  params: { name: name, location: location }
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: { name: name, location: location, suffix: suffix }
}

module network 'modules/network.bicep' = {
  name: 'network'
  params: { name: name, location: location }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: { name: name, location: location, suffix: suffix, apiPrincipalId: identity.outputs.principalId }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    name: name
    location: location
    suffix: suffix
    adminName: sqlAdminName
    adminClientId: sqlAdminClientId
    apiSubnetId: network.outputs.apiSubnetId
  }
}

module email 'modules/email.bicep' = {
  name: 'email'
  params: { name: name, suffix: suffix }
}

module web 'modules/web.bicep' = {
  name: 'web'
  params: { name: name, location: location }
}

module api 'modules/api.bicep' = {
  name: 'api'
  params: {
    name: name
    location: location
    suffix: suffix
    identityId: identity.outputs.id
    identityClientId: identity.outputs.clientId
    subnetId: network.outputs.apiSubnetId
    sqlServerHost: sql.outputs.serverHost
    databaseName: sql.outputs.databaseName
    storageAccountName: storage.outputs.accountName
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    webUrl: web.outputs.url
    entraClientId: entraClientId
    entraAudience: entraAudience
    allowedTenants: allowedTenants
  }
}

module functions 'modules/functions.bicep' = {
  name: 'functions'
  params: {
    name: name
    location: location
    suffix: suffix
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    dataStorageAccountName: storage.outputs.accountName
    deadlinesQueueName: storage.outputs.deadlinesQueueName
    emailServiceName: email.outputs.serviceName
    emailSender: email.outputs.sender
    apiUrl: api.outputs.url
    apiScope: '${entraAudience}/.default'
    webUrl: web.outputs.url
  }
}

output apiUrl string = api.outputs.url
output apiAppName string = api.outputs.name
output apiIdentityName string = identity.outputs.name
output apiIdentityClientId string = identity.outputs.clientId
output functionAppName string = functions.outputs.name
output sqlServerName string = sql.outputs.serverName
output sqlServerHost string = sql.outputs.serverHost
output databaseName string = sql.outputs.databaseName
output staticWebAppName string = web.outputs.name
output webUrl string = web.outputs.url
