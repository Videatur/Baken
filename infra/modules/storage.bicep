// Storage for the data of Baken: evidence files, digests of the audit ledger and the queue with deadlines.
param name string
param location string
param suffix string
param apiPrincipalId string

@description('How long a digest can\'t be changed or deleted by anyone.')
param digestRetentionDays int = 1825

resource account 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: '${name}data${suffix}'
  location: location
  sku: { name: 'Standard_ZRS' }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

resource blobs 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: account
  name: 'default'
  properties: {
    deleteRetentionPolicy: { enabled: true, days: 30 }
  }
}

resource evidence 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobs
  name: 'evidence'
}

resource digests 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobs
  name: 'ledger-digests'
}

// Write once, read many: whoever controls the database can't adapt the digests to a forged ledger.
// Lock the policy once the retention is final, a locked policy can only be made longer:
//   az storage container immutability-policy lock ...
resource digestsAreWriteOnce 'Microsoft.Storage/storageAccounts/blobServices/containers/immutabilityPolicies@2023-05-01' = {
  parent: digests
  name: 'default'
  properties: { immutabilityPeriodSinceCreationInDays: digestRetentionDays }
}

resource queues 'Microsoft.Storage/storageAccounts/queueServices@2023-05-01' = {
  parent: account
  name: 'default'
}

resource deadlines 'Microsoft.Storage/storageAccounts/queueServices/queues@2023-05-01' = {
  parent: queues
  name: 'incident-deadlines'
}

resource apiWritesBlobs 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(account.id, apiPrincipalId, 'blob-contributor')
  scope: account
  properties: {
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: roleDefinitions('Storage Blob Data Contributor').id
  }
}

// The API only puts messages on the queue, the functions read them.
resource apiSendsDeadlines 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(deadlines.id, apiPrincipalId, 'queue-sender')
  scope: deadlines
  properties: {
    principalId: apiPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: roleDefinitions('Storage Queue Data Message Sender').id
  }
}

output accountName string = account.name
output deadlinesQueueName string = deadlines.name
