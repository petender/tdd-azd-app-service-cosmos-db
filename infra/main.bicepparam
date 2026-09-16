using './main.bicep'

param location = 'swedencentral'
param environmentName = 'dev'
param projectName = 'app-service-cosmos-db'
param owner = readEnvironmentVariable('AZURE_OWNER')
param principalId = readEnvironmentVariable('AZURE_PRINCIPAL_ID')
param entraClientId = readEnvironmentVariable('AZURE_ENTRA_CLIENT_ID')
param phase = 'all'
param logAnalyticsDailyQuotaGb = '0.25'
param cosmosAutoscaleMaxThroughput = 1000
param appServicePlanCapacity = 1