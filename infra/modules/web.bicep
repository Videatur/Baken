// The React app is static files: Azure Static Web Apps serves them from a global CDN for free.
param name string
param location string

resource site 'Microsoft.Web/staticSites@2024-04-01' = {
  name: '${name}-web'
  location: location
  sku: { name: 'Free', tier: 'Free' }
  properties: {}
}

output url string = 'https://${site.properties.defaultHostname}'
output name string = site.name
