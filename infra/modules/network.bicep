// A small network with one purpose: the database only accepts connections from the API's subnet.
param name string
param location string

resource network 'Microsoft.Network/virtualNetworks@2024-01-01' = {
  name: '${name}-network'
  location: location
  properties: {
    addressSpace: { addressPrefixes: ['10.20.0.0/24'] }
    subnets: [
      {
        name: 'api'
        properties: {
          addressPrefix: '10.20.0.0/26'
          serviceEndpoints: [{ service: 'Microsoft.Sql' }]
          delegations: [
            {
              name: 'app-service'
              properties: { serviceName: 'Microsoft.Web/serverFarms' }
            }
          ]
        }
      }
    ]
  }
}

output apiSubnetId string = network.properties.subnets[0].id
