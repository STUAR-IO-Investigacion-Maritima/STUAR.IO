// Infraestructura de Stuar.io en Azure App Service (Linux): un plan compartido con dos aplicaciones, la web
// (Blazor) y la API. Se despliega en un grupo de recursos ya creado:
//
//   az deployment group create -g <grupo> -f infra/main.bicep -p @infra/main.parameters.local.json
//
// Las claves y los datos del titular llegan como parámetros desde un fichero local que no se sube al repositorio
// (ver infra/main.parameters.example.json). Volver a desplegar con ese fichero no borra ninguna configuración.

targetScope = 'resourceGroup'

@description('Región de Azure. Por defecto, la del grupo de recursos (Spain Central).')
param location string = resourceGroup().location

@description('Prefijo de los nombres de los recursos.')
param namePrefix string = 'stuario'

@description('Plan de App Service: B1 (básico) para empezar.')
param skuName string = 'B1'

@description('Clave de navegador de la Maps JavaScript API de Google (restringida al dominio de la web).')
@secure()
param googleMapsApiKey string = ''

@description('Clave de la API de MeteoSIX (MeteoGalicia).')
@secure()
param meteoSixApiKey string = ''

@description('Clave de la API de plataformas del Observatorio Costeiro (Xunta de Galicia).')
@secure()
param observatorioCosteiroApiKey string = ''

@description('Dominio principal de la web (p. ej. stuar.io); www.<dominio> redirige a él. Vacío si no hay dominio propio.')
param canonicalHost string = ''

@description('Datos del titular para el aviso legal y la política de privacidad.')
param legalOwnerName string = ''
param legalTaxId string = ''
param legalAddress string = ''
param legalContactEmail string = ''
param legalRegistryData string = ''
param legalHostingProvider string = 'Microsoft Ireland Operations Ltd. (Microsoft Azure), con servidores en la región Spain Central (Madrid, España)'

// Los nombres *.azurewebsites.net son globales: un sufijo estable por grupo de recursos evita colisiones.
var suffix = take(uniqueString(resourceGroup().id), 6)
var webName = '${namePrefix}-web-${suffix}'
var apiName = '${namePrefix}-api-${suffix}'
// Valor del catálogo de App Service (webAppStacks) para .NET 11 en Linux.
var linuxFxVersion = 'dotnet|11'

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${namePrefix}-plan'
  location: location
  kind: 'linux'
  sku: {
    name: skuName
  }
  properties: {
    reserved: true
  }
}

resource api 'Microsoft.Web/sites@2024-04-01' = {
  name: apiName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: false
    siteConfig: {
      linuxFxVersion: linuxFxVersion
      alwaysOn: true
      http20Enabled: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/health'
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'MeteoSix__ApiKey', value: meteoSixApiKey }
        { name: 'ObservatorioCosteiro__ApiKey', value: observatorioCosteiroApiKey }
      ]
    }
  }
}

resource web 'Microsoft.Web/sites@2024-04-01' = {
  name: webName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    // Blazor Server mantiene un circuito por visitante (WebSockets). Con una sola instancia no hace falta la
    // afinidad de sesión, que crearía las cookies ARRAffinity; si se escala a varias, actívala y actualiza la
    // política de cookies.
    clientAffinityEnabled: false
    siteConfig: {
      linuxFxVersion: linuxFxVersion
      alwaysOn: true
      webSocketsEnabled: true
      http20Enabled: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/health'
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'StuarApi__BaseUrl', value: 'https://${api.properties.defaultHostName}/' }
        { name: 'GoogleMaps__ApiKey', value: googleMapsApiKey }
        { name: 'CanonicalHost', value: canonicalHost }
        { name: 'Legal__OwnerName', value: legalOwnerName }
        { name: 'Legal__TaxId', value: legalTaxId }
        { name: 'Legal__Address', value: legalAddress }
        { name: 'Legal__ContactEmail', value: legalContactEmail }
        { name: 'Legal__RegistryData', value: legalRegistryData }
        { name: 'Legal__HostingProvider', value: legalHostingProvider }
      ]
    }
  }
}

output webAppName string = web.name
output apiAppName string = api.name
output webHostName string = web.properties.defaultHostName
output apiHostName string = api.properties.defaultHostName

@description('Valor del registro TXT asuid.<dominio> que pide Azure para validar el dominio propio.')
output customDomainVerificationId string = web.properties.customDomainVerificationId
