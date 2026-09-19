targetScope = 'resourceGroup'

@description('Azure region for all resources.')
param location string = 'swedencentral'

@description('Deployment environment name.')
@allowed([
  'dev'
  'prod'
])
param environmentName string = 'dev'

@description('Project identifier used in resource names and tags.')
param projectName string = 'app-service-cosmos-db'

@description('Owner applied to all resources for operational accountability.')
param owner string

@description('Optional object ID of the signed-in azd user for deployment-time data access.')
param principalId string

@description('Infrastructure phase to deploy.')
@allowed([
  'all'
  'foundation'
  'security'
  'data'
  'compute'
])
param phase string = 'all'

@description('Virtual network address space.')
param virtualNetworkAddressPrefix string = '10.30.0.0/24'

@description('App Service regional VNet integration subnet address prefix.')
param appIntegrationSubnetAddressPrefix string = '10.30.0.0/26'

@description('Private endpoint subnet address prefix.')
param privateEndpointSubnetAddressPrefix string = '10.30.0.64/27'

@description('Maximum daily Log Analytics ingestion in GB.')
param logAnalyticsDailyQuotaGb string = '0.25'

@description('Maximum autoscale throughput for the healthcare Cosmos DB container.')
@minValue(1000)
param cosmosAutoscaleMaxThroughput int = 1000

@description('Client ID of the single-tenant Microsoft Entra application used by App Service authentication. The nil GUID fallback is for validation only and leaves authentication fail-closed.')
param entraClientId string

@description('Number of workers in the App Service plan. Production zone redundancy requires at least two workers.')
@minValue(1)
param appServicePlanCapacity int = 1

var uniqueSuffix = uniqueString(resourceGroup().id)
var resourceToken = 'appcosmos'
var virtualNetworkName = 'vnet-${resourceToken}-${environmentName}-${uniqueSuffix}'
var appIntegrationSubnetName = 'snet-app-integration'
var privateEndpointSubnetName = 'snet-private-endpoints'
var logAnalyticsWorkspaceName = 'log-${resourceToken}-${environmentName}-${uniqueSuffix}'
var applicationInsightsName = 'appi-${resourceToken}-${environmentName}-${uniqueSuffix}'
var keyVaultName = take('kv-${resourceToken}-${environmentName}-${uniqueSuffix}', 24)
var cosmosAccountName = 'cosmos-${resourceToken}-${environmentName}-${uniqueSuffix}'
var appServicePlanName = 'asp-${resourceToken}-${environmentName}-${uniqueSuffix}'
var webAppName = 'app-${resourceToken}-${environmentName}-${uniqueSuffix}'
var cosmosPrivateDnsZoneName = 'privatelink.documents.azure.com'
var keyVaultPrivateDnsZoneName = 'privatelink.vaultcore.azure.net'
var virtualNetworkResourceId = resourceId('Microsoft.Network/virtualNetworks', virtualNetworkName)
var logAnalyticsWorkspaceResourceId = resourceId('Microsoft.OperationalInsights/workspaces', logAnalyticsWorkspaceName)
var applicationInsightsResourceId = resourceId('Microsoft.Insights/components', applicationInsightsName)
var keyVaultResourceId = resourceId('Microsoft.KeyVault/vaults', keyVaultName)
var cosmosAccountResourceId = resourceId('Microsoft.DocumentDB/databaseAccounts', cosmosAccountName)
var appServicePlanResourceId = resourceId('Microsoft.Web/serverfarms', appServicePlanName)
var cosmosPrivateDnsZoneResourceId = resourceId('Microsoft.Network/privateDnsZones', cosmosPrivateDnsZoneName)
var keyVaultPrivateDnsZoneResourceId = resourceId('Microsoft.Network/privateDnsZones', keyVaultPrivateDnsZoneName)
var appIntegrationSubnetResourceId = resourceId(
  'Microsoft.Network/virtualNetworks/subnets',
  virtualNetworkName,
  appIntegrationSubnetName
)
var privateEndpointSubnetResourceId = resourceId(
  'Microsoft.Network/virtualNetworks/subnets',
  virtualNetworkName,
  privateEndpointSubnetName
)
var tags = {
  Environment: environmentName
  ManagedBy: 'Bicep'
  Project: projectName
  Owner: owner
  SecurityControl: 'Ignore'
}

resource resourceGroupTags 'Microsoft.Resources/tags@2024-03-01' = {
  name: 'default'
  properties: {
    tags: tags
  }
}

module virtualNetwork 'br/public:avm/res/network/virtual-network:0.10.2' = if (phase == 'all' || phase == 'foundation') {
  name: 'virtual-network'
  params: {
    name: virtualNetworkName
    location: location
    addressPrefixes: [
      virtualNetworkAddressPrefix
    ]
    subnets: [
      {
        name: appIntegrationSubnetName
        addressPrefix: appIntegrationSubnetAddressPrefix
        delegation: 'Microsoft.Web/serverFarms'
      }
      {
        name: privateEndpointSubnetName
        addressPrefix: privateEndpointSubnetAddressPrefix
        privateEndpointNetworkPolicies: 'Disabled'
      }
    ]
    tags: tags
  }
}

module logAnalyticsWorkspace 'br/public:avm/res/operational-insights/workspace:0.16.1' = if (phase == 'all' || phase == 'foundation') {
  name: 'log-analytics-workspace'
  params: {
    name: logAnalyticsWorkspaceName
    location: location
    dataRetention: 30
    dailyQuotaGb: logAnalyticsDailyQuotaGb
    features: {
      disableLocalAuth: true
      enableLogAccessUsingOnlyResourcePermissions: true
    }
    tags: tags
  }
}

module applicationInsights 'br/public:avm/res/insights/component:0.8.0' = if (phase == 'all' || phase == 'foundation') {
  name: 'application-insights'
  params: {
    name: applicationInsightsName
    location: location
    workspaceResourceId: logAnalyticsWorkspaceResourceId
    disableLocalAuth: true
    retentionInDays: 30
    samplingPercentage: 20
    tags: tags
  }
  dependsOn: [
    logAnalyticsWorkspace
  ]
}

module cosmosPrivateDnsZone 'br/public:avm/res/network/private-dns-zone:0.8.1' = if (phase == 'all' || phase == 'foundation') {
  name: 'cosmos-private-dns-zone'
  params: {
    name: cosmosPrivateDnsZoneName
    virtualNetworkLinks: [
      {
        name: 'cosmos-vnet-link'
        registrationEnabled: false
        virtualNetworkResourceId: virtualNetworkResourceId
      }
    ]
    tags: tags
  }
  dependsOn: [
    virtualNetwork
  ]
}

module keyVaultPrivateDnsZone 'br/public:avm/res/network/private-dns-zone:0.8.1' = if (phase == 'all' || phase == 'foundation') {
  name: 'key-vault-private-dns-zone'
  params: {
    name: keyVaultPrivateDnsZoneName
    virtualNetworkLinks: [
      {
        name: 'key-vault-vnet-link'
        registrationEnabled: false
        virtualNetworkResourceId: virtualNetworkResourceId
      }
    ]
    tags: tags
  }
  dependsOn: [
    virtualNetwork
  ]
}

module keyVault 'br/public:avm/res/key-vault/vault:0.14.2' = if (phase == 'all' || phase == 'security') {
  name: 'key-vault'
  params: {
    name: keyVaultName
    location: location
    sku: 'standard'
    enablePurgeProtection: true
    enableRbacAuthorization: true
    enableVaultForDeployment: false
    enableVaultForDiskEncryption: false
    enableVaultForTemplateDeployment: false
    softDeleteRetentionInDays: 90
    publicNetworkAccess: 'Disabled'
    networkAcls: {
      bypass: 'None'
      defaultAction: 'Deny'
    }
    privateEndpoints: [
      {
        name: 'pep-${keyVaultName}'
        service: 'vault'
        subnetResourceId: privateEndpointSubnetResourceId
        privateDnsZoneGroup: {
          name: 'default'
          privateDnsZoneGroupConfigs: [
            {
              name: keyVaultPrivateDnsZoneName
              privateDnsZoneResourceId: keyVaultPrivateDnsZoneResourceId
            }
          ]
        }
        tags: tags
      }
    ]
    diagnosticSettings: [
      {
        name: 'send-to-log-analytics'
        workspaceResourceId: logAnalyticsWorkspaceResourceId
        logAnalyticsDestinationType: 'Dedicated'
        logCategoriesAndGroups: [
          {
            category: 'AuditEvent'
          }
          {
            category: 'AzurePolicyEvaluationDetails'
          }
        ]
        metricCategories: [
          {
            category: 'AllMetrics'
          }
        ]
      }
    ]
    roleAssignments: !empty(principalId)
      ? [
          {
            principalId: principalId
            principalType: 'User'
            roleDefinitionIdOrName: 'Key Vault Administrator'
          }
        ]
      : []
    tags: tags
  }
  dependsOn: [
    virtualNetwork
    keyVaultPrivateDnsZone
    logAnalyticsWorkspace
  ]
}

module cosmosDatabaseAccount 'br/public:avm/res/document-db/database-account:0.21.1' = if (phase == 'all' || phase == 'data') {
  name: 'cosmos-database-account'
  params: {
    name: cosmosAccountName
    location: location
    backupPolicyType: 'Continuous'
    backupPolicyContinuousTier: 'Continuous7Days'
    defaultConsistencyLevel: 'Session'
    disableKeyBasedMetadataWriteAccess: true
    disableLocalAuthentication: true
    minimumTlsVersion: 'Tls12'
    networkRestrictions: {
      networkAclBypass: 'None'
      publicNetworkAccess: 'Disabled'
    }
    zoneRedundant: true
    sqlDatabases: [
      {
        name: 'healthcare'
        containers: [
          {
            name: 'healthcare'
            paths: [
              '/clinicId'
            ]
            autoscaleSettingsMaxThroughput: cosmosAutoscaleMaxThroughput
            indexingPolicy: {
              automatic: true
              indexingMode: 'consistent'
            }
          }
        ]
      }
    ]
    sqlRoleAssignments: !empty(principalId)
      ? [
          {
            name: guid(cosmosAccountName, principalId, 'deployer-data-contributor')
            principalId: principalId
            roleDefinitionId: '00000000-0000-0000-0000-000000000002'
            scope: '${cosmosAccountResourceId}/dbs/healthcare/colls/healthcare'
          }
        ]
      : []
    privateEndpoints: [
      {
        name: 'pep-${cosmosAccountName}'
        service: 'Sql'
        subnetResourceId: privateEndpointSubnetResourceId
        privateDnsZoneGroup: {
          name: 'default'
          privateDnsZoneGroupConfigs: [
            {
              name: cosmosPrivateDnsZoneName
              privateDnsZoneResourceId: cosmosPrivateDnsZoneResourceId
            }
          ]
        }
        tags: tags
      }
    ]
    diagnosticSettings: [
      {
        name: 'send-to-log-analytics'
        workspaceResourceId: logAnalyticsWorkspaceResourceId
        logAnalyticsDestinationType: 'Dedicated'
        logCategoriesAndGroups: [
          {
            category: 'DataPlaneRequests'
          }
          {
            category: 'QueryRuntimeStatistics'
          }
          {
            category: 'ControlPlaneRequests'
          }
        ]
        metricCategories: [
          {
            category: 'Requests'
          }
        ]
      }
    ]
    tags: tags
  }
  dependsOn: [
    virtualNetwork
    cosmosPrivateDnsZone
    logAnalyticsWorkspace
  ]
}

module appServicePlan 'br/public:avm/res/web/serverfarm:0.7.0' = if (phase == 'all' || phase == 'compute') {
  name: 'app-service-plan'
  params: {
    name: appServicePlanName
    location: location
    kind: 'linux'
    reserved: true
    skuName: 'P0v3'
    skuCapacity: appServicePlanCapacity
    zoneRedundant: environmentName == 'prod'
    diagnosticSettings: [
      {
        name: 'send-to-log-analytics'
        workspaceResourceId: logAnalyticsWorkspaceResourceId
        metricCategories: [
          {
            category: 'AllMetrics'
          }
        ]
      }
    ]
    tags: tags
  }
}

module webApp 'br/public:avm/res/web/site:0.24.0' = if (phase == 'all' || phase == 'compute') {
  name: 'web-app'
  params: {
    name: webAppName
    location: location
    kind: 'app,linux'
    reserved: true
    serverFarmResourceId: appServicePlanResourceId
    managedIdentities: {
      systemAssigned: true
    }
    virtualNetworkSubnetResourceId: appIntegrationSubnetResourceId
    outboundVnetRouting: {
      allTraffic: true
    }
    publicNetworkAccess: 'Enabled'
    httpsOnly: true
    clientAffinityEnabled: false
    scmSiteAlsoStopped: true
    basicPublishingCredentialsPolicies: [
      {
        name: 'ftp'
        allow: false
      }
      {
        name: 'scm'
        allow: false
      }
    ]
    siteConfig: {
      alwaysOn: true
      ftpsState: 'Disabled'
      healthCheckPath: '/health/ready'
      http20Enabled: true
      linuxFxVersion: 'DOTNETCORE|10.0'
      minTlsVersion: '1.2'
      remoteDebuggingEnabled: false
      scmMinTlsVersion: '1.2'
      use32BitWorkerProcess: false
      vnetRouteAllEnabled: true
    }
    configs: [
      {
        name: 'appsettings'
        applicationInsightResourceId: applicationInsightsResourceId
        properties: {
          ASPNETCORE_ENVIRONMENT: environmentName == 'prod' ? 'Production' : 'Development'
          CosmosDb__ContainerName: 'healthcare'
          CosmosDb__DatabaseName: 'healthcare'
          CosmosDb__Endpoint: 'https://${cosmosAccountName}.documents.azure.com:443/'
          CosmosDb__SeedOnStartup: 'true'
        }
      }
      {
        name: 'authsettingsV2'
        properties: {
          globalValidation: {
            excludedPaths: [
              '/health/live'
              '/health/ready'
            ]
            requireAuthentication: true
            unauthenticatedClientAction: 'RedirectToLoginPage'
          }
          httpSettings: {
            requireHttps: true
          }
          identityProviders: {
            azureActiveDirectory: {
              enabled: true
              registration: {
                clientId: entraClientId
                openIdIssuer: '${environment().authentication.loginEndpoint}${tenant().tenantId}/v2.0'
              }
              validation: {
                allowedAudiences: [
                  'api://${entraClientId}'
                ]
              }
            }
          }
          platform: {
            enabled: true
            runtimeVersion: '~1'
          }
        }
      }
      {
        name: 'slotConfigNames'
        properties: {
          appSettingNames: [
            'ASPNETCORE_ENVIRONMENT'
            'CosmosDb__ContainerName'
            'CosmosDb__DatabaseName'
            'CosmosDb__Endpoint'
            'CosmosDb__SeedOnStartup'
          ]
        }
      }
    ]
    diagnosticSettings: [
      {
        name: 'send-to-log-analytics'
        workspaceResourceId: logAnalyticsWorkspaceResourceId
        logAnalyticsDestinationType: 'Dedicated'
        logCategoriesAndGroups: [
          {
            category: 'AppServiceHTTPLogs'
          }
          {
            category: 'AppServiceConsoleLogs'
          }
          {
            category: 'AppServicePlatformLogs'
          }
        ]
        metricCategories: [
          {
            category: 'AllMetrics'
          }
        ]
      }
    ]
    slots: [
      {
        name: 'staging'
        managedIdentities: {
          systemAssigned: true
        }
        virtualNetworkSubnetResourceId: appIntegrationSubnetResourceId
        outboundVnetRouting: {
          allTraffic: true
        }
        publicNetworkAccess: 'Enabled'
        httpsOnly: true
        clientAffinityEnabled: false
        scmSiteAlsoStopped: true
        basicPublishingCredentialsPolicies: [
          {
            name: 'ftp'
            allow: false
          }
          {
            name: 'scm'
            allow: false
          }
        ]
        siteConfig: {
          alwaysOn: true
          ftpsState: 'Disabled'
          healthCheckPath: '/health/ready'
          http20Enabled: true
          linuxFxVersion: 'DOTNETCORE|10.0'
          minTlsVersion: '1.2'
          remoteDebuggingEnabled: false
          scmMinTlsVersion: '1.2'
          use32BitWorkerProcess: false
          vnetRouteAllEnabled: true
        }
        configs: [
          {
            name: 'appsettings'
            applicationInsightResourceId: applicationInsightsResourceId
            properties: {
              ASPNETCORE_ENVIRONMENT: 'Staging'
              CosmosDb__ContainerName: 'healthcare'
              CosmosDb__DatabaseName: 'healthcare'
              CosmosDb__Endpoint: 'https://${cosmosAccountName}.documents.azure.com:443/'
              CosmosDb__SeedOnStartup: 'false'
            }
          }
          {
            name: 'authsettingsV2'
            properties: {
              globalValidation: {
                excludedPaths: [
                  '/health/live'
                  '/health/ready'
                ]
                requireAuthentication: true
                unauthenticatedClientAction: 'RedirectToLoginPage'
              }
              httpSettings: {
                requireHttps: true
              }
              identityProviders: {
                azureActiveDirectory: {
                  enabled: true
                  registration: {
                    clientId: entraClientId
                    openIdIssuer: '${environment().authentication.loginEndpoint}${tenant().tenantId}/v2.0'
                  }
                  validation: {
                    allowedAudiences: [
                      'api://${entraClientId}'
                    ]
                  }
                }
              }
              platform: {
                enabled: true
                runtimeVersion: '~1'
              }
            }
          }
        ]
        diagnosticSettings: [
          {
            name: 'send-to-log-analytics'
            workspaceResourceId: logAnalyticsWorkspaceResourceId
            logAnalyticsDestinationType: 'Dedicated'
            logCategoriesAndGroups: [
              {
                category: 'AppServiceHTTPLogs'
              }
              {
                category: 'AppServiceConsoleLogs'
              }
              {
                category: 'AppServicePlatformLogs'
              }
            ]
            metricCategories: [
              {
                category: 'AllMetrics'
              }
            ]
          }
        ]
        tags: tags
      }
    ]
    tags: union(tags, {
      'azd-service-name': 'web'
    })
  }
  dependsOn: [
    appServicePlan
    virtualNetwork
    applicationInsights
    logAnalyticsWorkspace
  ]
}

resource cosmosAccount 'Microsoft.DocumentDB/databaseAccounts@2024-05-15' existing = {
  name: cosmosAccountName
}

resource runtimeCosmosRoleDefinition 'Microsoft.DocumentDB/databaseAccounts/sqlRoleDefinitions@2024-05-15' = if (phase == 'all' || phase == 'compute') {
  parent: cosmosAccount
  name: guid(cosmosAccountResourceId, 'healthcare-runtime-role')
  properties: {
    roleName: 'Healthcare Runtime Item Contributor'
    type: 'CustomRole'
    assignableScopes: [
      cosmosAccountResourceId
    ]
    permissions: [
      {
        dataActions: [
          'Microsoft.DocumentDB/databaseAccounts/readMetadata'
          'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers/items/*'
          'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers/executeQuery'
          'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers/readChangeFeed'
        ]
      }
    ]
  }
  dependsOn: [
    cosmosDatabaseAccount
  ]
}

resource webAppCosmosRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-05-15' = if (phase == 'all' || phase == 'compute') {
  parent: cosmosAccount
  name: guid(cosmosAccountResourceId, webAppName, 'healthcare-runtime-role')
  properties: {
    principalId: webApp!.outputs.systemAssignedMIPrincipalId!
    roleDefinitionId: runtimeCosmosRoleDefinition.id
    scope: '${cosmosAccountResourceId}/dbs/healthcare/colls/healthcare'
  }
}

resource stagingCosmosRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-05-15' = if (phase == 'all' || phase == 'compute') {
  parent: cosmosAccount
  name: guid(cosmosAccountResourceId, webAppName, 'staging', 'healthcare-runtime-role')
  properties: {
    principalId: first(webApp!.outputs.slots)!.systemAssignedMIPrincipalId!
    roleDefinitionId: runtimeCosmosRoleDefinition.id
    scope: '${cosmosAccountResourceId}/dbs/healthcare/colls/healthcare'
  }
}

resource applicationInsightsExisting 'Microsoft.Insights/components@2020-02-02' existing = {
  name: applicationInsightsName
}

resource webAppMonitoringMetricsPublisher 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (phase == 'all' || phase == 'compute') {
  name: guid(applicationInsightsResourceId, webAppName, 'monitoring-metrics-publisher')
  scope: applicationInsightsExisting
  properties: {
    principalId: webApp!.outputs.systemAssignedMIPrincipalId!
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '3913510d-42f4-4e42-8a64-420c390055eb'
    )
  }
}

resource stagingMonitoringMetricsPublisher 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (phase == 'all' || phase == 'compute') {
  name: guid(applicationInsightsResourceId, webAppName, 'staging', 'monitoring-metrics-publisher')
  scope: applicationInsightsExisting
  properties: {
    principalId: first(webApp!.outputs.slots)!.systemAssignedMIPrincipalId!
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '3913510d-42f4-4e42-8a64-420c390055eb'
    )
  }
}

resource existingKeyVault 'Microsoft.KeyVault/vaults@2024-11-01' existing = {
  name: keyVaultName
}

resource webAppKeyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (phase == 'all' || phase == 'compute') {
  name: guid(keyVaultResourceId, webAppName, 'key-vault-secrets-user')
  scope: existingKeyVault
  properties: {
    principalId: webApp!.outputs.systemAssignedMIPrincipalId!
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '4633458b-17de-408a-b874-0445c86b69e6'
    )
  }
  dependsOn: [
    keyVault
  ]
}

resource stagingKeyVaultSecretsUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (phase == 'all' || phase == 'compute') {
  name: guid(keyVaultResourceId, webAppName, 'staging', 'key-vault-secrets-user')
  scope: existingKeyVault
  properties: {
    principalId: first(webApp!.outputs.slots)!.systemAssignedMIPrincipalId!
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '4633458b-17de-408a-b874-0445c86b69e6'
    )
  }
  dependsOn: [
    keyVault
  ]
}

@description('Resource ID of the App Service integration subnet.')
output appIntegrationSubnetResourceId string = resourceId('Microsoft.Network/virtualNetworks/subnets', virtualNetworkName, appIntegrationSubnetName)

@description('Resource ID of the private endpoint subnet.')
output privateEndpointSubnetResourceId string = resourceId('Microsoft.Network/virtualNetworks/subnets', virtualNetworkName, privateEndpointSubnetName)

@description('Cosmos DB account endpoint for passwordless application configuration.')
output cosmosEndpoint string = 'https://${cosmosAccountName}.documents.azure.com:443/'

@description('Cosmos DB for NoSQL database name used by the application.')
output cosmosDatabaseName string = 'healthcare'

@description('Cosmos DB for NoSQL container name used by the application.')
output cosmosContainerName string = 'healthcare'

@description('Key Vault URI for application configuration.')
output keyVaultUri string = 'https://${keyVaultName}.${environment().suffixes.keyvaultDns}/'

@description('Name of the App Service application for azd deployment discovery.')
output AZURE_APP_SERVICE_NAME string = webAppName
