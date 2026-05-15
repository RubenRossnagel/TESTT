# Lógica del código — Cliente Blazor WebAssembly API DRR

**Propósito de este documento:** explicar **toda** la arquitectura y el comportamiento del proyecto para que otra persona (o una IA como Google Notebook) pueda generar un **video explicativo** del código sin leer cada archivo por separado.

**Proyecto:** `WebAPI` (carpeta `WebAPI/` dentro del repositorio).  
**Stack:** Blazor WebAssembly, .NET 10, Bootstrap 5, JavaScript interop mínimo.  
**API consumida:** DRR en Azure (`DrrApi:BaseUrl` en `appsettings.json`).

---

## Índice

1. [Visión general](#1-visión-general)
2. [Estructura de carpetas y archivos](#2-estructura-de-carpetas-y-archivos)
3. [Arranque y inyección de dependencias](#3-arranque-y-inyección-de-dependencias)
4. [Navegación y páginas](#4-navegación-y-páginas)
5. [Pantalla principal y flujo de usuario](#5-pantalla-principal-y-flujo-de-usuario)
6. [Autenticación (UI + servicios + cookies)](#6-autenticación-ui--servicios--cookies)
7. [Cliente HTTP y modos Bearer](#7-cliente-http-y-modos-bearer)
8. [Catálogo OpenAPI (Swagger)](#8-catálogo-openapi-swagger)
9. [Explorador de operaciones](#9-explorador-de-operaciones)
10. [Panel de respuesta HTTP](#10-panel-de-respuesta-http)
11. [Grilla JSON tabular](#11-grilla-json-tabular)
12. [Modales y tecla Escape](#12-modales-y-tecla-escape)
13. [Secciones colapsables](#13-secciones-colapsables)
14. [Campos secretos (DrrSecretInput)](#14-campos-secretos-drrsecretinput)
15. [Registro de actividad (sin enlace en UI)](#15-registro-de-actividad-sin-enlace-en-ui)
16. [Infrastructure y modelos](#16-infrastructure-y-modelos)
17. [JavaScript y persistencia en el navegador](#17-javascript-y-persistencia-en-el-navegador)
18. [Estilos CSS](#18-estilos-css)
19. [Diagramas de secuencia](#19-diagramas-de-secuencia)
20. [Guion sugerido para video (10–15 min)](#20-guion-sugerido-para-video-1015-min)
21. [Índice alfabético de archivos](#21-índice-alfabético-de-archivos)

---

## 1. Visión general

### Qué hace la aplicación

Es un **cliente web** que corre **enteramente en el navegador** (WebAssembly). No hospeda la API de negocio: solo la **consume**.

```mermaid
flowchart LR
    subgraph Browser["Navegador"]
        WASM[Blazor WASM]
        UI[Componentes Razor]
        JS[JS: cookies, localStorage, Escape]
        WASM --> UI
        WASM --> JS
    end
    subgraph Azure["Servidor DRR"]
        AUTH["/Auth/TokenDeveloper, TokenUser"]
        API["/Producto, /Empresa, …"]
    end
    UI -->|HttpClient DrrApi| AUTH
    UI -->|Bearer desde cookies| API
```

### Cinco pilares funcionales

| # | Pilar | Descripción breve |
|---|--------|-------------------|
| 1 | **Auth en 2 pasos** | Company → DeveloperToken → UserToken |
| 2 | **Sesión persistente** | Cookies en el navegador (`drrAuthCookies.js`) |
| 3 | **Explorador Swagger** | Lista y ejecuta cualquier endpoint del JSON embebido |
| 4 | **Visualización** | JSON formateado, tabla paginada, copiar al portapapeles |
| 5 | **Log interno** | `ActivityLogService` (localStorage); sin botón en la UI actual |

---

## 2. Estructura de carpetas y archivos

```
WebAPI/
├── Program.cs                 # DI, HttpClients, arranque WASM
├── App.razor                  # Router
├── _Imports.razor             # Usings globales Razor
├── Pages/
│   ├── Home.razor             # Ruta / — pantalla principal
│   ├── Actividad.razor        # /actividad — log (URL directa)
│   ├── ApiTipadas.razor       # Pruebas servicios tipados
│   ├── Login.razor            # Redirección a /
│   └── ApiExplorer.razor      # Redirección a /
├── Layout/
│   └── MainLayout.razor       # Layout + ModalEscapeHost
├── Components/                # UI reutilizable (ver tabla abajo)
├── Services/                  # Lógica HTTP, auth, catálogo, estado
├── Infrastructure/            # Utilidades puras (JSON, query string)
├── Models/                    # DTOs y resultados
├── Configuration/
│   └── DrrApiOptions.cs       # BaseUrl
├── Helpers/
│   └── HttpMethodStyle.cs     # Colores de métodos HTTP
└── wwwroot/
    ├── appsettings.json
    ├── swagger/v1/swagger.json
    ├── css/app.css
    └── js/                    # drrAuthCookies, drrJsonGrid, drrModalEscape
```

### Tabla de componentes Razor

| Archivo | Responsabilidad |
|---------|-----------------|
| `DrrAuthPanel.razor` | Login developer + user, colapsable |
| `DrrCollapsibleSection.razor` | Sección genérica expandir/colapsar |
| `DrrSecretInput.razor` | Input password con botón ojo |
| `DrrModal.razor` | Modal Bootstrap + empresa + Escape |
| `ModalEscapeHost.razor` | Puente JS ↔ `ModalEscapeStack` |
| `ApiOperationsExplorer.razor` | Explorador completo |
| `HttpMethodBadge.razor` | Badge GET/POST/… con color |
| `DrrApiResponsePanel.razor` | Respuesta HTTP colapsable |
| `JsonDataGridModal.razor` | Grilla fullscreen |
| `JsonGridColumnPickerModal.razor` | Configurar columnas |
| `JsonResponsePreviewModal.razor` | Vista previa JSON |
| `ApiHttpResponsePanel.razor` | (legacy/auxiliar si se usa) |

---

## 3. Arranque y inyección de dependencias

### `Program.cs` — línea por línea (concepto)

1. `WebAssemblyHostBuilder.CreateDefault` — host WASM.
2. `RootComponents.Add<App>("#app")` — monta la app en `index.html`.
3. `Configure<DrrApiOptions>` — lee `DrrApi` de `appsettings.json`.
4. **HttpClient default** — `BaseAddress` = origen del WASM (estáticos, swagger).
5. **HttpClient `"DrrApi"`** — `BaseAddress` = URL Azure (API real).
6. Registro **scoped** de todos los servicios (una instancia por “sesión” de pestaña).

### Servicios registrados

| Tipo | Clase | Rol |
|------|-------|-----|
| `IAuthSessionStore` | `AuthCookieSessionStore` | Cookies de tokens |
| `IDrrAuthService` | `DrrAuthService` | POST login |
| `IDrrBearerTokenProvider` | `DrrBearerTokenProvider` | Armar Bearer según modo |
| `IDrrApiClient` | `DrrApiClient` | HTTP genérico + log |
| `ISwaggerCatalogService` | `SwaggerCatalogService` | Parsear OpenAPI |
| `IJsonGridLayoutStore` | `JsonGridLayoutStore` | Layout grilla |
| `IActivityLog` | `ActivityLogService` | Log local |
| `IEmpresaApiService` | `EmpresaApiService` | GET tipados empresa |
| `IProductoApiService` | `ProductoApiService` | GET tipados producto |
| — | `ActiveCompanyState` | Nombre empresa en UI |
| — | `ModalEscapeStack` | Pila modales para Escape |

**Importante:** la UI **nunca** crea `HttpClient` manualmente; siempre inyecta servicios.

---

## 4. Navegación y páginas

### `App.razor`

Router estándar Blazor → `RouteView` + `MainLayout`.

### Rutas

| Ruta | Comportamiento |
|------|----------------|
| `/` | `Home.razor` — única pantalla de producto |
| `/actividad` | Lista log (`IActivityLog`); **no hay enlace** en Home |
| `/api-tipadas` | Demos de `EmpresaApiService` / `ProductoApiService` |
| `/login`, `/explorador-api` | Redirigen a `/` |

### `MainLayout.razor`

- Contenedor Bootstrap mínimo (sin menú).
- Incluye `<ModalEscapeHost />` (listener Escape global).

---

## 5. Pantalla principal y flujo de usuario

### `Pages/Home.razor`

**Estado local:**

- `_isAuthenticated` — ambos tokens listos.
- `_opsModalOpen` — modal explorador abierto/cerrado.
- `_explorer` — referencia a `ApiOperationsExplorer` para `RefreshCatalogAsync`.

**Secuencia visual:**

1. Si hay `CompanyState.DisplayName` → banner azul “Empresa activa”.
2. Título “Cliente API DRR”.
3. `DrrAuthPanel` → `OnAuthenticationChanged`.
4. Si autenticado → texto verde + botón “Ver operaciones API”.
5. `DrrModal` con `ApiOperationsExplorer` cuando `_opsModalOpen`.

**Al abrir el modal:** `RefreshCatalogAsync()` recarga catálogo Swagger si hace falta.

**Query `?ops=1`:** abre el modal al cargar (deep link simple).

---

## 6. Autenticación (UI + servicios + cookies)

### 6.1 UI — `DrrAuthPanel.razor`

Dos columnas (`col-lg-6`), cada una con `DrrCollapsibleSection`:

| Sección | Campos | Botón | Colapsado por defecto si… |
|---------|--------|-------|---------------------------|
| 1 — DeveloperToken | Company token, usuario dev, contraseña | Obtener DeveloperToken | Ya hay `_developerToken` |
| 2 — UserToken | Usuario API, contraseña | Obtener UserToken | Ya hay `_userToken` |

**`@key` en collapsible:** fuerza re-mount al cambiar estado de token para aplicar `DefaultExpanded` correcto tras cookies.

**HeaderActions:** botón “Cerrar sesión” (visible aunque colapsado).

**Tras cada login:**

- `PersistSessionAsync()` → cookies.
- `DrrApiResponsePanel` con respuesta (sin grilla).
- `AuthResponseJsonParser.TryParseCompanyName` → `ActiveCompanyState`.

**Logout developer:** `ClearDeveloperSessionAsync` — borra company, dev, user, nombres.  
**Logout user:** `ClearUserSessionAsync` — solo user y nombre API.

### 6.2 `DrrAuthService.cs`

| Método | HTTP | Authorization header | Body |
|--------|------|----------------------|------|
| `RequestDeveloperTokenAsync` | POST `Auth/TokenDeveloper` | Bearer company | `{ user, pwd }` |
| `RequestUserTokenAsync` | POST `Auth/TokenUser` | Bearer developer | `{ user, pwd }` |

`TokenResponseReader` extrae token del JSON. Errores → `AuthOperationResult` con mensaje UI.

### 6.3 `AuthCookieSessionStore.cs` + `drrAuthCookies.js`

**Claves (`DrrWeb_`):**

- `devTok`, `userTok`, company, nombres de usuario, nombre empresa display.

**Troceo:** valores > ~3,2 KB en Base64 se parten en varias cookies (`__n`, `__0`, …).

**Blazor:** `IJSRuntime` → `drrAuthCookies.get/set/remove`.

### 6.4 `DrrBearerTokenProvider.cs` + `DrrApiAuthMode`

| Modo | Bearer enviado |
|------|----------------|
| `None` | (sin header) |
| `Company` | Company token |
| `Developer` | Developer token |
| `DeveloperUser` | `{dev}.{user}` |
| `App` | Error UI: requiere token app manual |

Si falta token → `DrrApiClient` **no llama** a la red; devuelve mensaje claro.

---

## 7. Cliente HTTP y modos Bearer

### `DrrApiClient.SendInternalAsync` — algoritmo

```
1. Armar path + query (QueryStringBuilder: omitir vacíos y "null")
2. Si AuthMode != None:
     - manualBearer del explorador OR GetBearerAsync()
     - si falla → return error sin HTTP
3. Si UseIdempotencyKey → header Idempotency-Key: GUID
4. Si hay body y no GET/HEAD → StringContent JSON
5. HttpClient "DrrApi".SendAsync
6. Leer status, reason, content-type, body completo
7. ActivityLog Info/Warn/Error
8. return DrrApiOperationResult
```

### `DrrApiOperationResult`

Campos usados en UI: `Ok`, `HttpStatus`, `FullResponseBody`, `ResponseSnippet`, `UserMessage`, `ResponseContentType`, `ResponseReasonPhrase`.

### Servicios tipados

`EmpresaApiService` / `ProductoApiService` → `DrrApiCallFactory.Get(...)` → `SendAndDeserializeAsync<T>`.

---

## 8. Catálogo OpenAPI (Swagger)

### `SwaggerCatalogService.cs`

1. GET `swagger/v1/swagger.json` desde origen WASM (cache `_document`).
2. Recorre `paths` × verbos HTTP → `SwaggerOperationInfo`.
3. Ordena por Tag, Path, Method.
4. `GetSchemaExampleJsonAsync` — genera JSON ejemplo desde `components/schemas`.

### `SwaggerOperationInfo`

Propiedades clave: `Tag`, `Method`, `Path`, `Parameters`, `HasRequestBody`, `AuthMode`, `RelativePath`, `DisplayKey`.

El **AuthMode** se infiere en el parseo (seguridad Swagger).

---

## 9. Explorador de operaciones

### `ApiOperationsExplorer.razor` — layout

```
┌─────────────────┬──────────────────────────────┐
│ [Filtrar ▼]     │  GET /Producto               │
│  buscar | tag   │  Parámetros consulta [▼]     │
│─────────────────│  Bearer manual <details>     │
│ lista endpoints │  body JSON (si POST)         │
│ (scroll)        │  [Ejecutar]                  │
│                 │──────────────────────────────│
│                 │  Respuesta API [panel]       │
└─────────────────┴──────────────────────────────┘
```

### Filtros (colapsable)

- `_filterText` — busca en path, method, summary.
- `_selectedTag` — filtra por tag OpenAPI.

### Selección por defecto — `ApplyDefaultProductoSelectionAsync`

1. Tag `Producto` (case insensitive).
2. Operación `GET` + path `/Producto`.
3. `SelectOperationAsync` — limpia params, carga ejemplo body si aplica.

### Parámetros de consulta (colapsable)

- Todos los parámetros con `In != "path"` (query, header en swagger, etc.).
- Título: “Parámetro de consulta” o “Parámetros de consulta (N filtros)”.
- `@key="_selected.DisplayKey"` — al cambiar endpoint, nueva sección expandida.

### `ExecuteAsync`

- Arma `DrrApiCall` con query solo de valores “usables”.
- Bearer manual opcional.
- Scroll a respuesta vía `drrScrollIntoView`.

---

## 10. Panel de respuesta HTTP

### `DrrApiResponsePanel.razor`

**Parámetros:**

- `Result` — `DrrApiOperationResult`.
- `ShowGridButton` — false en login, true en explorador.
- `SectionTitle`, `DefaultExpanded`.

**Encabezado (siempre):**

- Toggle expandir.
- Badge HTTP.
- **Colapsado + hay contenido:** botones icono (previsualizar, copiar, grilla).
- `@onclick:stopPropagation` en acciones.

**Expandido:**

- Preview JSON truncado (600 chars).
- Botones con texto completo.

**Hijos:**

- `JsonResponsePreviewModal` — body indentado.
- `JsonDataGridModal` — si `ShowGridButton`.

**Nueva respuesta:** resetea `_lastResultKey` → vuelve a expandir si `DefaultExpanded`.

### `ApiResponseTextFormatter`

- `PrettifyBody` — JSON indentado.
- `FormatDump` — texto para portapapeles (status + body).
- `ToDrrApiResult` — convierte `AuthOperationResult` → `DrrApiOperationResult`.

---

## 11. Grilla JSON tabular

### Pipeline de datos

```
FullResponseBody (string JSON)
    → JsonTabularDataParser.TryParse
    → TabularDataSet (columnas, filas, IsComplex)
    → JsonDataGridModal renderiza tabla
    → JsonGridCellFormatter por celda
```

### `JsonTabularDataParser`

- Busca array en: `data`, `Data`, `items`, `results`, … o raíz.
- Columnas ordenadas con preferencia: id, codigo, nombre, precios, …
- `TabularColumnMeta.IsComplex` — objetos/arrays.

### `JsonGridCellFormatter`

- Escalar → texto.
- Complejo → resumen “N ítems: campo=valor | …”.
- Tooltip con más detalle.

### `JsonDataGridModal.razor`

- Modal fullscreen (`DrrModal`).
- Paginación 50 filas.
- Drag columnas en `<th>`, resize en borde.
- Botón **Columnas** → `JsonGridColumnPickerModal`.
- `OnGridModalCloseAsync` → `SaveLayoutAsync`.

### `JsonGridColumnPickerModal.razor`

- Modal flotante (backdrop propio).
- Checkboxes visibilidad, drag orden en lista.
- Cambios en vivo con `AutoSave: false`.
- **Cerrar (Listo / X / backdrop):** `AutoSave: true` + `OnClose`.
- Registrado en `ModalEscapeStack` (Escape cierra picker antes que grilla).

### `JsonGridLayoutStore` + `drrJsonGrid.js`

Persiste en `localStorage`: orden, anchos, visibilidad por `gridKey`.

---

## 12. Modales y tecla Escape

### Problema

Blazor WASM **no soporta** `@onkeydown:window` en esta versión (provoca error de atributo inválido).

### Solución

1. **`ModalEscapeStack`** (C# scoped) — lista LIFO de `(Guid, Func<Task> close)`.
2. **`drrModalEscape.js`** — `document.addEventListener('keydown', …)` en fase capture; si `Escape` → `dotNetRef.invokeMethodAsync('OnEscapeKey')`.
3. **`ModalEscapeHost`** en `MainLayout` — registra el callback una vez al primer render.
4. **`DrrModal`** y **`JsonGridColumnPickerModal`** — al abrir `Register`, al cerrar `Unregister`.

**Comportamiento anidado:** grilla abierta + picker abierto → Escape cierra picker; segundo Escape cierra grilla; tercero cierra explorador.

### `DrrModal.razor`

- Parámetros: `IsOpen`, `Title`, `OnClose`, `SizeClass`, clases CSS, `CloseOnBackdrop`, `CloseOnEscape`.
- Muestra empresa activa si `ActiveCompanyState.DisplayName` existe.
- Backdrop click → `OnClose` si `CloseOnBackdrop`.

---

## 13. Secciones colapsables

### `DrrCollapsibleSection.razor`

| Parámetro | Uso |
|-----------|-----|
| `Title` | Texto cabecera |
| `ChildContent` | Cuerpo al expandir |
| `HeaderActions` | Botones en cabecera (ej. cerrar sesión) |
| `DefaultExpanded` | Estado inicial (solo en `OnInitialized`) |
| `WrapperClass`, `HeaderClass`, `BodyClass` | Estilos |

**Toggle:** botón con chevron `bi-chevron-down` / `bi-chevron-right`.

**Usos:**

- Login developer / user.
- Filtros del explorador.
- Parámetros query del endpoint seleccionado.

---

## 14. Campos secretos (DrrSecretInput)

### Implementación

- `<input>` nativo con `type` password o text según `_revealed`.
- `@oninput` → **solo** `ValueChanged.InvokeAsync` (nunca asignar `Value` dentro del hijo: rompe Blazor).
- Padre usa `@bind-Value` **sin** `@bind-Value:event="oninput"` (en componentes custom `oninput` no es parámetro válido).

### Dónde se usa

- Company token, contraseñas login.
- Bearer manual en explorador.

---

## 15. Registro de actividad (sin enlace en UI)

### `ActivityLogService`

- Clave localStorage: `drr_webapi_activity_log`.
- Máximo 500 entradas.
- Categorías: `Auth.*`, `Explorer.*`, `Api.*`, etc.
- **No escribe tokens** en claro (convención).

### `Pages/Actividad.razor`

- Ruta `/actividad` sigue funcionando si se escribe la URL.
- **Se quitó** el enlace “Registro de actividad” de `Home.razor`.

---

## 16. Infrastructure y modelos

### Infrastructure/

| Archivo | Función |
|---------|---------|
| `JsonTabularDataParser.cs` | JSON → tabla |
| `JsonGridCellFormatter.cs` | Celda → texto + tooltip |
| `ApiResponseTextFormatter.cs` | Dump, prettify, conversión auth |
| `AuthResponseJsonParser.cs` | Nombre empresa del JSON login |
| `QueryStringBuilder.cs` | Dictionary → query string |

### Models/ destacados

| Tipo | Uso |
|------|-----|
| `LoginSessionSnapshot` | Snapshot cookies |
| `DrrApiCall` | Una llamada HTTP |
| `DrrApiOperationResult` | Resultado crudo |
| `AuthOperationResult` | Resultado login |
| `TabularDataSet`, `TabularCellValue` | Grilla |
| `JsonGridLayoutPreferences` | Persistencia columnas |
| `JsonGridColumnPickerResult` | Resultado picker (orden, visibilidad, AutoSave) |

---

## 17. JavaScript y persistencia en el navegador

| Archivo / global | Función |
|------------------|---------|
| `drrAuthCookies.js` | Cookies troceadas |
| `drrJsonGrid.js` | `loadLayout` / `saveLayout` |
| `drrModalEscape.js` | Escape → .NET |
| `drrCopyToClipboard` | Portapapeles respuestas |
| `drrScrollIntoView` | Scroll a panel respuesta |
| `ActivityLogService` | `localStorage` log |
| `JsonGridLayoutStore` | `localStorage` layout grilla |

---

## 18. Estilos CSS

Archivo: `wwwroot/css/app.css`. Prefijo **`api-`**.

| Clase | Uso |
|-------|-----|
| `api-method-get/post/...` | Colores Swagger |
| `api-explorer-*` | Modal explorador fullscreen |
| `api-response-panel-*` | Panel respuesta + acciones compactas |
| `api-collapsible-*` | Secciones colapsables |
| `api-json-grid-*` | Tabla, resize, paginación |
| `api-column-picker-*` | Modal columnas |
| `api-secret-toggle` | Botón ojo |
| `api-company-banner` | Banner empresa |
| `api-modal-company` | Empresa en modal |

---

## 19. Diagramas de secuencia

### Login completo

```mermaid
sequenceDiagram
    participant U as Usuario
    participant H as Home + DrrAuthPanel
    participant A as DrrAuthService
    participant API as API DRR
    participant C as AuthCookieSessionStore
    participant Co as ActiveCompanyState

    U->>H: Obtener DeveloperToken
    H->>A: RequestDeveloperTokenAsync(company, user, pwd)
    A->>API: POST Auth/TokenDeveloper
    API-->>A: JSON + DeveloperToken
    A-->>H: AuthOperationResult
    H->>C: SaveAsync (cookies)
    H->>Co: SetDisplayName (si JSON trae company)
    U->>H: Obtener UserToken
    H->>A: RequestUserTokenAsync(dev, user, pwd)
    A->>API: POST Auth/TokenUser
    API-->>H: UserToken
    H->>C: SaveAsync
    Note over H: IsFullyAuthenticated = true
```

### Ejecutar GET /Producto en explorador

```mermaid
sequenceDiagram
    participant U as Usuario
    participant E as ApiOperationsExplorer
    participant Cat as SwaggerCatalogService
    participant C as DrrApiClient
    participant B as DrrBearerTokenProvider
    participant API as API DRR

    U->>E: Abrir modal operaciones
    E->>Cat: GetOperationsAsync (cache)
    E->>E: ApplyDefaultProductoSelectionAsync
    U->>E: Ejecutar (query opcional)
    E->>C: SendAsync(DrrApiCall)
    C->>B: GetBearerAsync(DeveloperUser)
    B-->>C: dev.user
    C->>API: GET /Producto?...
    API-->>C: JSON lista productos
    C-->>E: DrrApiOperationResult
    E->>E: DrrApiResponsePanel
    U->>E: Ver en grilla
    E->>E: JsonTabularDataParser → JsonDataGridModal
```

### Escape con modales anidados

```mermaid
sequenceDiagram
    participant U as Usuario
    participant JS as drrModalEscape.js
    participant H as ModalEscapeHost
    participant S as ModalEscapeStack
    participant P as JsonGridColumnPickerModal
    participant G as JsonDataGridModal

    Note over G,P: Grilla abierta, picker abierto
    U->>JS: Tecla Escape
    JS->>H: OnEscapeKey()
    H->>S: TryCloseTopAsync()
    S->>P: CloseAsync (top)
    U->>JS: Escape otra vez
    S->>G: OnGridModalCloseAsync
```

---

## 20. Guion sugerido para video (10–15 min)

| Min | Tema | Archivos / conceptos a mostrar |
|-----|------|--------------------------------|
| 0:00 | Qué es el proyecto | `DOCUMENTACION.md`, demo en `/` |
| 1:00 | WASM vs API Azure | `Program.cs` HttpClient `DrrApi` |
| 2:00 | Pantalla Home | `Home.razor`, banner empresa |
| 3:00 | Login colapsable + secretos | `DrrAuthPanel`, `DrrCollapsibleSection`, `DrrSecretInput` |
| 4:30 | Cookies y sesión | `AuthCookieSessionStore`, `drrAuthCookies.js` |
| 5:30 | Auth HTTP | `DrrAuthService`, Swagger Auth paths |
| 6:30 | Abrir explorador | `DrrModal`, default GET /Producto |
| 8:00 | Ejecutar y respuesta | `ApiOperationsExplorer`, `DrrApiResponsePanel` |
| 9:00 | Grilla JSON | `JsonTabularDataParser`, `JsonDataGridModal`, columnas |
| 10:30 | Escape y modales | `ModalEscapeStack`, `drrModalEscape.js` |
| 11:30 | Bearer y DrrApiClient | `DrrBearerTokenProvider`, `DrrApiClient` |
| 12:30 | Swagger embebido | `swagger.json`, `SwaggerCatalogService` |
| 13:30 | Mantenimiento | Actualizar swagger, `app.css`, servicios tipados |
| 14:30 | Cierre | Mapa de carpetas sección 2 |

**Tips para Notebook LM:** subir este archivo + `DOCUMENTACION.md` + opcionalmente `Program.cs`, `Home.razor`, `DrrAuthPanel.razor`, `ApiOperationsExplorer.razor`, `DrrApiClient.cs`.

---

## 21. Índice alfabético de archivos

| Archivo | Una línea |
|---------|-----------|
| `ApiOperationsExplorer.razor` | UI explorador Swagger |
| `ApiResponseTextFormatter.cs` | Formato respuestas y clipboard |
| `App.razor` | Router |
| `AuthCookieSessionStore.cs` | Persistencia tokens en cookies |
| `AuthResponseJsonParser.cs` | Nombre empresa desde JSON |
| `ActivityLogService.cs` | Log en localStorage |
| `ActiveCompanyState.cs` | Estado UI nombre empresa |
| `DrrApiClient.cs` | Cliente HTTP central |
| `DrrApiCall.cs` | Modelo de una llamada |
| `DrrApiCallFactory.cs` | Factory GET tipados |
| `DrrAuthPanel.razor` | UI login |
| `DrrAuthService.cs` | HTTP login |
| `DrrBearerTokenProvider.cs` | Resolución Bearer |
| `DrrCollapsibleSection.razor` | UI colapsable genérica |
| `DrrApiResponsePanel.razor` | UI respuesta HTTP |
| `DrrModal.razor` | Modal reutilizable |
| `DrrSecretInput.razor` | Input con ojo |
| `drrAuthCookies.js` | Cookies troceadas |
| `drrJsonGrid.js` | Layout grilla localStorage |
| `drrModalEscape.js` | Tecla Escape |
| `EmpresaApiService.cs` | API empresa tipada |
| `Home.razor` | Página principal |
| `HttpMethodBadge.razor` | Badge método HTTP |
| `JsonDataGridModal.razor` | Modal grilla |
| `JsonGridCellFormatter.cs` | Formato celdas |
| `JsonGridColumnPickerModal.razor` | Picker columnas |
| `JsonGridLayoutStore.cs` | Persistencia layout |
| `JsonResponsePreviewModal.razor` | Preview JSON |
| `JsonTabularDataParser.cs` | JSON → filas/columnas |
| `MainLayout.razor` | Layout + Escape host |
| `ModalEscapeHost.razor` | Bridge Escape JS |
| `ModalEscapeStack.cs` | Pila cierre modales |
| `ProductoApiService.cs` | API producto tipada |
| `Program.cs` | DI y arranque |
| `QueryStringBuilder.cs` | Query string |
| `SwaggerCatalogService.cs` | Parser OpenAPI |
| `TokenResponseReader.cs` | Lee token del JSON |
| `wwwroot/appsettings.json` | BaseUrl |
| `wwwroot/swagger/v1/swagger.json` | Catálogo API |
| `wwwroot/css/app.css` | Estilos |

---

*Documento alineado al código actual: .NET 10, secciones colapsables, Escape por JS, sin enlace a actividad en Home, Producto por defecto en explorador, `DrrSecretInput` sin bind:event oninput en el padre.*
