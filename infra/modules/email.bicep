// Azure Communication Services sends the reminders. The domain that Azure provides works at once;
// for real use, link your own domain so the e-mails don't end up between the spam.
param name string
param suffix string

resource emailService 'Microsoft.Communication/emailServices@2023-04-01' = {
  name: '${name}-email-${suffix}'
  location: 'global'
  properties: { dataLocation: 'Europe' }
}

resource domain 'Microsoft.Communication/emailServices/domains@2023-04-01' = {
  parent: emailService
  name: 'AzureManagedDomain'
  location: 'global'
  properties: { domainManagement: 'AzureManaged' }
}

resource service 'Microsoft.Communication/communicationServices@2023-04-01' = {
  name: '${name}-communication-${suffix}'
  location: 'global'
  properties: {
    dataLocation: 'Europe'
    linkedDomains: [domain.id]
  }
}

output serviceName string = service.name
output sender string = 'DoNotReply@${domain.properties.mailFromSenderDomain}'
