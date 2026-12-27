// The reminder workflow on a Flex Consumption plan: it sleeps for hours between two reminders,
// so paying per execution is far cheaper than a server that is always on.
param name string
param location string
param suffix string
param appInsightsConnectionString string
param dataStorageAccountName string
param deadlinesQueueName string
param emailServiceName string
param emailSender string
param apiUrl string
param apiScope string
param webUrl string

// Durable Functions keeps the state of its workflows in blobs, queues and tables of the app's own account.
var hostStorageRoles = [
  'Storage Blob Data Owner'
  'Storage Queue Data Contributor'
  'Storage Table Data Contributor'
]

resource dataStorage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: dataStorageAccountName
}

resource dataQueues 'Microsoft.Storage/storageAccounts/queueServices@2023-05-01' existing = {
  parent: dataStorage
  name: 'default'
}

// The trigger creates this queue only when it is needed, and by then it may not have the rights.
resource poisonQueue 'Microsoft.Storage/storageAccounts/queueServices/queues@2023-05-01' = {
  parent: dataQueues
  name: '${deadlinesQueueName}-poison'
}

resource emailService 'Microsoft.Communication/communicationServices@2023-04-01' existing = {
  name: emailServiceName
}

resource hostStorage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: '${name}func${suffix}'
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

resource hostBlobs 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: hostStorage
  name: 'default'
}

resource deployments 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: hostBlobs
  name: 'deployments'
}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${name}-func-plan'
  location: location
  kind: 'functionapp'
  sku: { tier: 'FlexConsumption', name: 'FC1' }
  properties: { reserved: true }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: '${name}-func-${suffix}'
  location: location
  kind: 'functionapp,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${hostStorage.properties.primaryEndpoints.blob}${deployments.name}'
          authentication: { type: 'SystemAssignedIdentity' }
        }
      }
      runtime: { name: 'dotnet-isolated', version: '10.0' }
      scaleAndConcurrency: { maximumInstanceCount: 40, instanceMemoryMB: 2048 }
    }
    siteConfig: {
      appSettings: [
        { name: 'AzureWebJobsStorage__accountName', value: hostStorage.name }
        { name: 'Storage__queueServiceUri', value: dataStorage.properties.primaryEndpoints.queue }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
        { name: 'BakenApi__BaseAddress', value: apiUrl }
        { name: 'BakenApi__Scope', value: apiScope }
        { name: 'Web__BaseAddress', value: webUrl }
        { name: 'Email__Endpoint', value: 'https://${emailService.properties.hostName}' }
        { name: 'Email__Sender', value: emailSender }
      ]
    }
  }
}

resource hostStorageAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = [
  for role in hostStorageRoles: {
    name: guid(hostStorage.id, functionApp.id, role)
    scope: hostStorage
    properties: {
      principalId: functionApp.identity.principalId
      principalType: 'ServicePrincipal'
      roleDefinitionId: roleDefinitions(role).id
    }
  }
]

// The trigger reads messages and moves one that keeps failing to the poison queue.
// Only the queues: the functions never touch the evidence or the digests.
resource queueAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(dataQueues.id, functionApp.id, 'queue-contributor')
  scope: dataQueues
  properties: {
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: roleDefinitions('Storage Queue Data Contributor').id
  }
}

resource emailAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(emailService.id, functionApp.id, 'email-sender')
  scope: emailService
  properties: {
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: roleDefinitions('Communication and Email Service Owner').id
  }
}

output name string = functionApp.name
