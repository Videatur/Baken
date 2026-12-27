using 'main.bicep'

param entraClientId = '00000000-0000-0000-0000-000000000000'
param entraAudience = 'api://00000000-0000-0000-0000-000000000000'
param allowedTenants = []

// The identity the pipeline signs in with: it runs the migrations.
param sqlAdminName = 'baken-deploy'
param sqlAdminClientId = readEnvironmentVariable('AZURE_CLIENT_ID', '00000000-0000-0000-0000-000000000000')
