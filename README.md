# Stuar.io

Consulta de variables climatológicas y meteorológicas de las rías gallegas, con una sección de **Observación** y otra de **Predicción**.

## Estructura

```
Stuar.IO.slnx               API, web y tests (lo que compila la integración continua)
Stuar.IO.App.slnx           App móvil y las bibliotecas que usa
├── src/
│   ├── Stuar.IO.Contracts   DTOs, rutas y opciones JSON compartidas (API, web y app)
│   ├── Stuar.IO.Client      Cliente HTTP tipado de la API (IStuarApiClient)
│   ├── Stuar.IO.Api         API REST ASP.NET Core (Minimal APIs + OpenAPI)
│   ├── Stuar.IO.UI          Interfaz compartida: páginas, componentes, estilos, fuentes y scripts
│   ├── Stuar.IO.Web         Web Blazor (render en servidor, interactividad Server)
│   └── Stuar.IO.App         App .NET MAUI Blazor Hybrid para Android e iOS
├── tests/
│   └── Stuar.IO.Api.Tests   Tests de integración de la API (xUnit + WebApplicationFactory)
└── tools/
    └── zonas-produccion     Script que genera el contorno de las zonas de producción de moluscos
```

Dependencias: `Web → UI → Client → Contracts`, `App → UI` y `Api → Contracts`. Ni la web ni la app referencian la
API directamente: la consumen por HTTP.

## Requisitos

- SDK de .NET 11 (fijado en `global.json`, `11.0.101` o superior de la misma banda).

## Ejecución en local

En dos terminales:

```bash
dotnet run --project src/Stuar.IO.Api --launch-profile http   # http://localhost:5106
dotnet run --project src/Stuar.IO.Web --launch-profile http   # http://localhost:5162
```

La web localiza la API con la clave `StuarApi:BaseUrl` (ver `src/Stuar.IO.Web/appsettings*.json`).

En desarrollo la API expone el documento OpenAPI en `/openapi/v1.json` y un health check en `/health`.

## Endpoints actuales

| Método | Ruta                  | Descripción                  |
|--------|-----------------------|------------------------------|
| GET    | `/api/v1/rias`        | Listado de rías gallegas     |
| GET    | `/api/v1/rias/{id}`   | Detalle de una ría           |
| GET    | `/api/v1/observacion/plataformas` | Últimas medidas de las plataformas del Observatorio Costeiro |
| GET    | `/api/v1/observacion/estaciones`  | Últimas medidas de las estaciones de MeteoGalicia junto a las rías |
| GET    | `/api/v1/costa/bateas`            | Bateas de cultivo de mejillón y polígonos de bateas (Pesca de Galicia) |
| GET    | `/api/v1/costa/zonas-produccion`  | Contorno de las zonas de producción de moluscos delimitadas (por ahora, GAL-09/06) |
| GET    | `/api/v1/observacion/poligonos-bateas` | Estado (abierto/cerrado por biotoxinas) de cada polígono de bateas (INTECMAR) |
| GET    | `/api/v1/prediccion/punto?lat=&lon=` | Predicción horaria de MeteoSIX en un punto: atmósfera, oleaje y agua |
| GET    | `/health`             | Estado del servicio          |

## Fuente de datos: Observatorio Costeiro da Xunta de Galicia

Las plataformas océano-meteorológicas (boyas y estaciones) se obtienen de la API pública de la Xunta
(`https://apis-ext.xunta.gal/mgplatpubapi/v1/api/`), que exige una clave en la cabecera `apikey`.
La clave **no se guarda en el repositorio**; configúrala así:

```bash
dotnet user-secrets init --project src/Stuar.IO.Api
dotnet user-secrets set "ObservatorioCosteiro:ApiKey" "<tu clave>" --project src/Stuar.IO.Api
```

En producción, usa la variable de entorno `ObservatorioCosteiro__ApiKey`. Sin clave, la API arranca
igualmente y ese endpoint responde `503`. La respuesta se guarda en caché 5 minutos (`ObservatorioCosteiro:CacheDuration`).

Solo se muestran las últimas medidas **válidas** (código de validación 1) de intervalo **10 minutal**,
con el mismo criterio que la web del Observatorio. No se muestran las componentes U/V/W por celda de los perfiles de corriente.

**Atribución obligatoria.** El aviso legal permite usar libremente la información siempre que se
mencione expresamente a **INTECMAR, DXCASCC-MeteoGalicia y CETMAR** como fuentes. Además, cada plataforma
muestra la fórmula de su documento «Cómo citar». Los textos están centralizados en
`Stuar.IO.Contracts/Observation/ObservatorioCosteiroAttribution.cs` para que la app MAUI los reutilice.

## Tests

```bash
dotnet test
```

## Diseño

Inspirado en la estructura de [observatoriocosteiro.gal](https://observatoriocosteiro.gal/) (cabecera fija, hero a pantalla completa, sección «Qué es», tarjetas de cifras y mosaico de accesos) con una paleta verde. Los colores están definidos como variables CSS al principio de `src/Stuar.IO.UI/wwwroot/app.css`.

## Fuente de datos: MeteoGalicia

Las estaciones meteorológicas de la costa se obtienen de los servicios JSON públicos de MeteoGalicia
(`https://servizos.meteogalicia.gal/mgrss/observacion/`), que **no requieren clave**:

- `listaEstacionsMeteo.action`: catálogo de estaciones (caché de 12 h).
- `ultimos10minEstacionsMeteo.action?idEst=…`: últimas medidas 10-minutales (caché de 5 min).

**Estaciones de costa.** Cada estación se asigna a la ría más cercana, tomando su centro aproximado.
Se conservan las que están a `MaxDistanceToRiaKm` (12 km) o menos y a `MaxAltitudeMeters` (100 m) o menos.
Los dos umbrales se configuran en la sección `MeteoGalicia` de `appsettings.json`.

**Calidad.** Solo se muestran datos con código de validación 1 (válido original) o 5 (válido interpolado).
Los nombres de los parámetros se traducen al castellano en `MeteoGaliciaParameters.cs`; los que no aparecen en esa tabla no se muestran.

**Atribución.** Las condiciones de reutilización de la Xunta de Galicia permiten el uso comercial y no comercial
con la obligación de citar la fuente y sin desnaturalizar el contenido. Cada tarjeta indica «Fuente: MeteoGalicia»
y la sección incluye la mención completa (`MeteoGaliciaAttribution.cs`).


## Mapa de la costa (Google Maps)

El componente central de Observación y Predicción es `CoastMap` (`src/Stuar.IO.UI/Components/Shared/CoastMap.razor`
y `wwwroot/js/coast-map.js`): un mapa de Google Maps con los elementos singulares de la costa. De momento son las
bateas de cultivo de mejillón (puntos) y los polígonos de bateas (áreas). Al pulsar una batea o un polígono se abre
su ficha.

En Observación el mapa muestra además las **estaciones meteorológicas de MeteoGalicia** de la costa (círculos
azules, en gris si su último dato tiene más de 3 horas). Al pulsar una se ven sus últimas medidas, agrupadas como en
las tarjetas, con un enlace a su tarjeta en la página. Las capas se piden con `/mapa/elementos.json?estado=true&estaciones=true`
(parámetros `ShowHarvestStatus` y `ShowWeatherStations` de `CoastMap`).

También muestra las **plataformas del Observatorio Costeiro** (boyas y estaciones océano-meteorológicas), como rombos
morados, con la cita que exige el Observatorio en su ficha (`&plataformas=true`, parámetro `ShowPlatforms`).
Mientras no se configure `ObservatorioCosteiro:ApiKey`, la API responde 503 y esta capa queda vacía, sin aviso en
el mapa: la sección de plataformas de la página ya explica que falta la conexión.

- Las bateas se pintan en un único lienzo (canvas) sobre el mapa, no como marcadores, para que miles de puntos no
  ralenticen el navegador.
- El navegador pide los datos a la web (`/mapa/elementos.json`, comprimido y con caché de 1 h), nunca directamente
  a la API ni a las fuentes.
- El mapa se abre encuadrado en las Rías Baixas (de Muros-Noia a Baiona; `RIAS_BAIXAS` en `coast-map.js`). El zoom
  se ajusta al tamaño de la pantalla.

Necesita una clave de navegador de la **Maps JavaScript API**. Restríngela en Google Cloud a los dominios de la web,
porque viaja en la página. Autoriza el dominio entero (por ejemplo `localhost:5162/*`), no páginas sueltas,
porque el mapa está en Observación y en Predicción. No la guardes en el repositorio:

```bash
dotnet user-secrets init --project src/Stuar.IO.Web
dotnet user-secrets set "GoogleMaps:ApiKey" "<clave>" --project src/Stuar.IO.Web
# o bien la variable de entorno GoogleMaps__ApiKey
```

Sin clave, las páginas muestran un aviso en lugar del mapa.

## Fuente de datos: Pesca de Galicia (bateas)

Las bateas y los polígonos salen del visor público de cuadrículas de Pesca de Galicia (Consellería do Mar):
`https://www.pescadegalicia.gal/ubicacion-cuadriculas/visor`. No hay API documentada, así que el cliente reproduce
lo que hace el visor: abre la página para obtener la cookie de sesión y el token CSRF, y pide con POST
`cargar-mapa` (cuadrículas) y `cargar-poligonos` (contornos). Las coordenadas llegan en ETRS89 / UTM 29N y se
convierten a WGS84.

- **Bateas:** solo las cuadrículas ocupadas cuyo subtipo es «Batea» (unas 3.600). Se descartan las libres, las que
  están en trámite y las líneas de cultivo o jaulas. Si la ubicación del registro difiere de la física, se indica.
- **Caché:** 24 h (`PescaDeGalicia:CacheDuration`). Si el visor falla, se sirven los últimos datos obtenidos y no se
  reintenta hasta pasados 5 minutos. Sin datos previos, la API responde 502.
- **Atribución:** su aviso legal permite la reutilización, también comercial, citando la fuente y sin desnaturalizar
  la información. La cita está en `PescaDeGaliciaAttribution` y aparece bajo el mapa y en el aviso legal.
- Si el visor cambia de formato, los tests con fixtures seguirán pasando: revisa la descarga real
  (`GET /api/v1/costa/bateas`) cuando falle en producción.

## Fuente de datos: INTECMAR (estado de los polígonos)

En Observación, el mapa colorea cada polígono de bateas, y las bateas que contiene, según su estado para
biotoxinas marinas: abierto (verde), cerrado (rojo), parcialmente cerrado (ámbar) o sin datos (gris).

- **Servicio:** API REST pública del INTECMAR, documentada en
  `https://www.intecmar.gal/Informacion/ServizoEstadoZonas.pdf`. Se usa
  `GET https://www.intecmar.gal/Api/EstadoZonasProducion/EstadoZonasBiotoxinas?Tipo=BI_CV` («Cultivos en viveiros
  flotantes»), que no necesita clave.
- **Caché:** 15 minutos (`Intecmar:CacheDuration`). No se sirven datos antiguos si el INTECMAR falla: el mapa
  muestra las bateas y avisa de que falta el estado.
- **Cruce con los polígonos:** las zonas del INTECMAR y los polígonos de Pesca de Galicia no comparten
  identificadores. `IntecmarZoneMatcher` los asocia por nombre con reglas como «A Pobra X» → «Caramiñal X»,
  «Grove X» → «O Grove X» o «Bueu A1» → «Bueu A», más dos excepciones explícitas. Un polígono con varias zonas
  está parcialmente cerrado si solo algunas lo están.
- **Zonas sin polígono:** si el INTECMAR añade una zona que no encaja, aparece en `unmatchedZones` y en el log como
  aviso. Revisa entonces las reglas.
- **Lo que no se interpreta:** los códigos de situación (B1, C3, D, CC…) se muestran tal cual, porque su definición
  (Orde do 14 de novembro de 1995) no está publicada en un formato verificable.

## Histórico de datos

La API guarda copias periódicas de las fuentes para poder estudiarlas más adelante (p. ej. si hay relación entre la
meteorología y los cierres del INTECMAR). Se guarda la **respuesta original** de cada fuente, sin interpretar, en
ficheros JSON por líneas (`.jsonl`), uno por día (UTC):

| Ruta | Qué contiene | Cuándo |
|------|--------------|--------|
| `intecmar/estado-zonas/AAAA/MM/AAAA-MM-DD.jsonl` | Estado de **todas** las zonas de producción (bateas, marisqueo, etc.), con el tipo de toxina | La primera consulta de cada día y cada vez que cambia (se consulta cada 30 min) |
| `meteogalicia/10min/AAAA/MM/AAAA-MM-DD.jsonl` | Últimas medidas 10-minutales de las estaciones junto a las rías (viento medio, rachas, dirección, temperatura, humedad, lluvia, radiación…) | Cada vez que cambian (se consulta cada 5 min) |
| `meteogalicia/horarios/AAAA/MM/AAAA-MM-DD.jsonl` | Datos horarios de las últimas 48 h, para rellenar huecos (MeteoGalicia no incluye ahí la velocidad media del viento) | Una vez al día, a partir de las 02:00 UTC |

Cada línea es `{"capturedUtc": "...", "source": "<URL consultada>", "sha256": "...", "data": <respuesta original>}`.

- **En Azure** se guarda en la cuenta de almacenamiento `<prefijo><sufijo>hist`, contenedor `historico`. La API
  escribe con su identidad administrada; no hay claves de acceso ni acceso público, y lo borrado se puede recuperar
  durante 30 días. Para leerlo, pon tu id. de Entra ID en `archiveReaderObjectId`
  (`az ad signed-in-user show --query id -o tsv`) y descárgalo, por ejemplo:
  `az storage blob download-batch --account-name <cuenta> -s historico -d ./historico --auth-mode login`.
- **En local** está desactivado. Para probarlo, arranca la API con `Archive__Enabled=true`: escribe en
  `src/Stuar.IO.Api/App_Data/historico` (excluido de git).
- La configuración está en la sección `Archive` de `appsettings.json` (intervalos, horas del resumen horario, etc.).

## Fuente de datos: zonas de producción (BOE + OpenStreetMap)

La zona GAL-09/06 (ensenadas de Rianxo y Vilagarcía y estuario del río Ulla, que incluye Carril) se dibuja en los
dos mapas, por debajo de los polígonos de bateas, con las islas como huecos.

- **Límites por mar:** la línea punta Chazo – punta Campelo – punta Sinas de la
  [Orden APA/827/2025](https://www.boe.es/buscar/act.php?id=BOE-A-2025-15979), con las coordenadas ETRS89 UTM 29N
  de la orden.
- **Límite por tierra:** la línea de costa de [OpenStreetMap](https://www.openstreetmap.org/copyright) (ODbL, hay
  que citarla), que remonta el Ulla hasta donde OpenStreetMap deja de marcarla como costa (Catoira).
- **Generación:** `python3 tools/zonas-produccion/build_gal_09_06.py` descarga la costa por Overpass, la cierra
  con la línea de la orden, la simplifica (10 m) y escribe `src/Stuar.IO.Api/Coast/ProductionZones/gal-09-06.json`,
  que la API lleva como recurso incrustado. No se ejecuta en la compilación: solo hace falta volver a lanzarlo si
  cambia la orden o se quiere actualizar la costa.
- El contorno es orientativo, y así se indica en la ficha de la zona y en el aviso legal.

## Fuente de datos: MeteoSIX (predicción)

En Predicción, el mapa muestra las mismas bateas y polígonos. Al pinchar uno, la ficha muestra la predicción de
MeteoSIX en ese punto para el plazo elegido en el selector del mapa: ahora, 12 h, 24 h, 48 h o 72 h. Al cambiar
el plazo, la ficha abierta se actualiza sin volver a pedir datos.

Desde la ficha, «Ver gráficas de la predicción» abre la página del elemento: `/prediccion/batea/{nº de registro}`
o `/prediccion/poligono/{nombre}`. Tiene una gráfica por variable, todas con el mismo eje temporal:

- **Atmósfera:** temperatura, precipitación, viento con flechas de dirección, humedad y nubosidad, y presión.
- **Oleaje:** altura con dirección, y periodo.
- **Agua:** temperatura y salinidad.

Debajo va la tabla hora a hora. Las gráficas son SVG generado en el servidor
(`Components/Shared/ForecastChart.razor`). El elemento `<stuar-forecast-chart>` (`wwwroot/js/forecast-chart.js`)
añade la línea de lectura y la ayuda emergente, sincronizadas entre gráficas y también con el teclado.

- **Servicio:** `GET https://servizos.meteogalicia.gal/apiv5/getNumericForecastInfo`
  ([documentación](https://www.meteogalicia.gal/web/modelos-numericos/meteosix)). Es gratuito, pero exige una
  clave (`API_KEY`), que se pide en esa misma página. Sin clave, la API responde 503 y la ficha lo indica.

  ```bash
  dotnet user-secrets init --project src/Stuar.IO.Api
  dotnet user-secrets set "MeteoSix:ApiKey" "<clave>" --project src/Stuar.IO.Api
  # o bien la variable de entorno MeteoSix__ApiKey
  ```

- **Bajo demanda:** MeteoSIX admite como mucho 20 puntos por petición, así que no se consulta para las 3.600
  bateas a la vez. Se pide solo el punto que se pincha (la batea o el centro del polígono).
- **Tres peticiones por punto:** una por grupo, porque cada grupo sale de un modelo distinto. Atmósfera usa WRF;
  oleaje, SWAN o WW3; agua (temperatura y salinidad), MOHID o ROMS. Si el punto queda fuera de la malla de un
  modelo (excepción 216), los demás grupos se muestran y la ficha lo indica.
- **Caché:** una hora (`MeteoSix:CacheDuration`), en una malla de 0,005° (unos 500 m, `MeteoSix:GridDegrees`): las
  bateas cercanas comparten la misma consulta.
- **Plazos:** cada modelo llega hasta un plazo distinto. MOHID cubre las rías unas 48 h; WRF, SWAN y WW3, de 3 a
  4 días. A un plazo sin datos, la ficha muestra «Sin predicción a este plazo».
- **Formato:** la API v5 no tiene una especificación pública en vigor (el PDF del manual da 404). El cliente se ha
  escrito con la guía de la v4 y es tolerante: horas con desfase abreviado («+01»), valores `-9999` y `null`
  como ausencia de dato, y excepciones globales o por punto. Los fixtures de los tests reproducen ese formato.
  Cuando haya clave, conviene contrastarlos con una respuesta real.

## Despliegue en Azure

La API y la web se publican en **Azure App Service (Linux, .NET 11)**, en la región **Spain Central**, con un plan
**B1** compartido. La infraestructura está en `infra/main.bicep`. GitHub Actions
(`.github/workflows/azure.yml`) compila y prueba cada cambio, y publica en Azure cada push a `main`.

### 1. Infraestructura (una vez)

```bash
az login
az group create -n stuario-rg -l spaincentral
cp infra/main.parameters.example.json infra/main.parameters.local.json   # rellénalo; no se sube (.gitignore)
az deployment group create -g stuario-rg -f infra/main.bicep -p @infra/main.parameters.local.json
```

El fichero local lleva las claves (Google Maps, MeteoSIX, Observatorio Costeiro) y los datos del titular para los
textos legales. Esos valores acaban en la configuración de cada App Service. Para cambiar una clave, edita el
fichero y vuelve a desplegar: el despliegue reescribe toda la configuración con lo que haya en él.

### 2. Acceso de GitHub a Azure (una vez)

Se usa OpenID Connect: GitHub no guarda ninguna contraseña de Azure.

1. Crea una aplicación de Microsoft Entra ID y dale el rol *Website Contributor* sobre el grupo `stuario-rg`.
2. Añádele una credencial federada para `repo:STUAR-IO-Investigacion-Maritima/STUAR.IO:environment:production`.
3. En GitHub, en *Settings → Environments*, crea el entorno `production`. En *Settings → Secrets and variables →
   Actions → Variables*, define:
   - `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` y `AZURE_SUBSCRIPTION_ID`;
   - `AZURE_API_APP` y `AZURE_WEB_APP`, con los nombres que devuelve el despliegue de Bicep.

Mientras `AZURE_CLIENT_ID` no exista, el flujo solo compila y pasa los tests.

### 3. Dominio propio

1. En el DNS del dominio, crea un registro `TXT asuid.<dominio>` con el valor `customDomainVerificationId` que
   devuelve el despliegue.
2. Crea también un `CNAME` hacia `<web>.azurewebsites.net` (para un subdominio como `www`) o un registro `A` hacia
   la IP de la web (para el dominio raíz).
3. Después, desde la CLI:

   ```bash
   az webapp config hostname add -g stuario-rg --webapp-name <web> --hostname <dominio>
   az webapp config ssl create -g stuario-rg -n <web> --hostname <dominio>     # certificado gestionado, gratuito
   az webapp config ssl bind -g stuario-rg -n <web> --certificate-thumbprint <huella> --ssl-type SNI
   ```

4. Añade el dominio a las restricciones de la clave de Google Maps (`https://<dominio>/*`).

### Notas

- La web necesita WebSockets (Blazor Server), y el Bicep los activa. La afinidad de sesión está desactivada: con una
  sola instancia no hace falta, y así Azure no crea las cookies `ARRAffinity`. Si se escala a varias instancias,
  hay que activarla y añadir esas cookies a la política de cookies.
- Las dos aplicaciones exponen `/health`, que App Service usa para comprobar que responden.
- La API es pública, porque la futura app móvil la usará. La predicción de MeteoSIX va por puntos y se guarda en
  caché, pero conviene añadir un límite de peticiones antes de difundir la API.

## App móvil (.NET MAUI)

`src/Stuar.IO.App` es una app **Blazor Hybrid** para Android e iOS. Muestra las mismas páginas que la web (las de
`Stuar.IO.UI`) dentro de una vista web nativa, sin servidor propio:

- Llama directamente a la API pública (`StuarApi:BaseUrl`, la de Azure).
- El mapa no pide `/mapa/*.json`, porque no hay web detrás: `coast-map.js` recibe una referencia a .NET
  (`dataSource`) y le pide los mismos datos (`CoastMapDataSource`, que también usan los endpoints de la web).
- Lo que cambia entre web y app se declara en `StuarUiHost` (modo de renderizado del mapa y origen de sus datos).

### Requisitos

```bash
dotnet workload install maui-mobile
```

- **Android**: JDK 21 y el SDK de Android. El SDK se puede instalar desde el propio proyecto (acepta sus licencias):
  `dotnet build src/Stuar.IO.App -t:InstallAndroidDependencies -f net11.0-android -p:AndroidSdkDirectory=$HOME/Library/Android/sdk -p:AcceptAndroidSDKLicenses=True`
- **iOS**: un Mac con Xcode (de la App Store) y, para un iPhone real o la App Store, una cuenta de Apple Developer.

### Configuración

La app empaqueta `Resources/Raw/appsettings.json` (en el repositorio, sin claves) y, si existe,
`Resources/Raw/appsettings.local.json` (fuera del repositorio): la clave de Google Maps y los datos del titular para
los textos legales. Copia `src/Stuar.IO.App/appsettings.local.example.json` en esa carpeta y complétalo.

La clave de Google Maps de la app viaja dentro del paquete: usa una clave **distinta** de la de la web, limitada a la
Maps JavaScript API. La vista web de la app no tiene el dominio de la web, así que la clave de la web no sirve para
la app: Google la rechaza con `RefererNotAllowedMapError`. En la clave de la app, en **Restricciones de aplicación →
Sitios web**, añade:

| Plataforma | Origen de la vista web | Sitio que hay que permitir |
|------------|------------------------|----------------------------|
| Android    | `https://0.0.0.1`      | `https://0.0.0.1/*`        |
| iOS        | `app://0.0.0.1`        | `__app_url__/0.0.0.1/*`    |

En iOS, Google no admite el esquema `app://`: lo convierte en `http://__app_url__/0.0.0.1/...`, que es lo que hay
que autorizar (poner `app://0.0.0.1/*` no funciona). Las restricciones «Aplicaciones Android» o «Aplicaciones iOS»
no sirven aquí: son para los SDK nativos de Maps, no para la Maps JavaScript API.

### Compilar y ejecutar

```bash
dotnet build src/Stuar.IO.App -f net11.0-android -t:Run     # emulador o móvil Android conectado
dotnet build src/Stuar.IO.App -f net11.0-ios -t:Run         # simulador de iOS (necesita Xcode)
```

## Textos legales

La web incluye tres páginas enlazadas desde el pie: `/aviso-legal` (art. 10 LSSI-CE, fuentes de los datos y
exención de responsabilidad), `/privacidad` (RGPD y LOPDGDD) y `/cookies` (art. 22.2 LSSI-CE).

Los datos del titular se leen de la sección `Legal` de la configuración (`src/Stuar.IO.Web/appsettings.json` en la web)
(`OwnerName`, `TaxId`, `Address`, `ContactEmail`, `RegistryData` si es una sociedad, `HostingProvider` y
`LogRetentionDays`). Mientras quede algún marcador entre corchetes, las páginas muestran un aviso en desarrollo.
Al modificar los textos, actualiza `LegalTexts.LastUpdated`.

Revisa la política de cookies y la de privacidad cada vez que se añada analítica, formularios, mapas u otros
servicios de terceros.
