# Lógica del código — Cliente Blazor WebAssembly API DRR

Documento orientado a entender **cómo está armada la aplicación**, **qué hace cada pieza** y **cómo fluyen los datos** de punta a punta. Sirve como guion para un video explicativo o para onboarding técnico.

---

## 1. Qué es esta aplicación

Es un **cliente web** (Blazor WebAssembly) que corre en el navegador del usuario. No es el servidor de la API DRR: **consume** la API publicada en Azure (`drrsystemas4.azurewebsites.net` por defecto).

Responsabilidades principales:

1. **Autenticación en dos pasos** (Company token → DeveloperToken → UserToken).
2. **Persistir la sesión** en cookies del navegador para no repetir login en cada visita.
3. **Explorar y ejecutar** cualquier endpoint descrito en OpenAPI/Swagger.
4. **Visualizar respuestas** (texto, JSON formateado, tabla paginada).
5. **Registrar actividad** local (éxitos, advertencias, errores) sin exponer secretos en claro en el log.

```mermaid
flowchart TB
    subgraph Browser["Navegador (Blazor WASM)"]
        UI[Páginas y componentes Razor]
        Cookies[drrAuthCookies.js + localStorage]
        UI --> Cookies
    end
    subgraph Azure["API DRR (Azure)"]
        Auth["/Auth/TokenDeveloper, TokenUser"]
        Biz["/Empresa, /Producto, …"]
    end
    UI -->|HttpClient DrrApi| Auth
    UI -->|Bearer desde cookies| Biz
```

---

## 2. Estructura de carpetas (mapa mental)

| Carpeta / archivo | Rol |
|-------------------|-----|
| `Program.cs` | Registro de servicios DI, HttpClient nombrado `DrrApi`, arranque WASM |
| `Pages/` | Rutas: `Home.razor` (principal), `Actividad.razor`, redirecciones |
| `Components/` | UI reutilizable: login, modales, explorador, grilla, respuestas |
| `Services/` | Lógica de negocio HTTP: auth, cliente API, catálogo Swagger, cookies |
| `Infrastructure/` | Utilidades puras: parseo JSON tabular, formateo respuestas, query string |
| `Models/` | DTOs, resultados de operación, preferencias de grilla |
| `wwwroot/` | Estáticos: `appsettings.json`, `swagger.json`, CSS, JS interop |
| `Configuration/` | `DrrApiOptions` (BaseUrl) |

---

## 3. Arranque: `Program.cs`

Al iniciar la app WASM:

1. Se monta la raíz en `#app` (`App.razor` → `Router`).
2. Se lee configuración: `DrrApi:BaseUrl` desde `wwwroot/appsettings.json`.
3. Se registran servicios **scoped** (una instancia por “sesión” de usuario en el tab):

| Servicio | Implementación | Función |
|----------|----------------|---------|
| `IAuthSessionStore` | `AuthCookieSessionStore` | Leer/escribir tokens en cookies vía JS |
| `IDrrAuthService` | `DrrAuthService` | POST a Auth/TokenDeveloper y TokenUser |
| `IDrrBearerTokenProvider` | `DrrBearerTokenProvider` | Resolver qué Bearer usar según modo |
| `IDrrApiClient` | `DrrApiClient` | Ejecutar cualquier llamada HTTP a DRR |
| `ISwaggerCatalogService` | `SwaggerCatalogService` | Parsear `swagger.json` embebido |
| `IJsonGridLayoutStore` | `JsonGridLayoutStore` | Persistir layout de grilla en localStorage |
| `ActiveCompanyState` | (clase simple) | Nombre visible de empresa en UI |
| `IActivityLog` | `ActivityLogService` | Log en memoria + persistencia local |

El `HttpClient` llamado **`DrrApi`** tiene `BaseAddress` apuntando al servidor DRR (no al origen del WASM). Las peticiones de negocio salen siempre por ahí.

---

## 4. Navegación y pantalla principal

### `App.razor`

Router estándar de Blazor: cada `@page` en `Pages/` define una ruta.

### `Pages/Home.razor` (`/`)

Orquesta la experiencia principal:

1. Muestra **banner de empresa activa** si `ActiveCompanyState.DisplayName` tiene valor (parseado del JSON de login).
2. Renderiza **`DrrAuthPanel`** (login en dos columnas).
3. Si `OnAuthenticationChanged` indica sesión completa → mensaje verde + botón **Ver operaciones API**.
4. Abre **`DrrModal`** con **`ApiOperationsExplorer`** dentro.

La empresa activa se actualiza cuando el login devuelve JSON con nombre de compañía (`AuthResponseJsonParser`).

### Rutas auxiliares

- `/actividad` — lista el log de `IActivityLog`.
- `/login`, `/explorador-api` — redirigen a `/`.
- `/api-tipadas` — prueba servicios C# tipados (`EmpresaApiService`, `ProductoApiService`).

---

## 5. Autenticación: flujo completo

### 5.1 UI — `DrrAuthPanel.razor`

Dos tarjetas en paralelo:

| Paso | Entrada usuario | Acción | Resultado |
|------|-----------------|--------|-----------|
| 1 | Company token, usuario dev, contraseña | `OnDeveloperLoginAsync` | `DeveloperToken` en memoria + cookies |
| 2 | Usuario API, contraseña | `OnUserLoginAsync` | `UserToken` en memoria + cookies |

Campos sensibles usan **`DrrSecretInput`**: alterna `password` / `text` con icono de ojo.

Tras cada login exitoso:

- Se guarda snapshot en cookies (`PersistSessionAsync`).
- Se muestra **`DrrApiResponsePanel`** con la respuesta HTTP del auth (sin botón de grilla).
- Se parsea nombre de empresa del JSON si existe.

**Cerrar sesión:**

- Usuario: solo borra UserToken (`ClearUserSessionAsync`).
- Developer: borra todo el stack de tokens (`ClearDeveloperSessionAsync`).

### 5.2 Servicio — `DrrAuthService.cs`

- **TokenDeveloper:** `POST Auth/TokenDeveloper` con header `Authorization: Bearer {companyToken}` y body `{ user, pwd }`.
- **TokenUser:** `POST Auth/TokenUser` con header `Authorization: Bearer {developerToken}` y mismo body.

`TokenResponseReader` extrae el token del JSON de respuesta. Los errores HTTP se traducen a `AuthOperationResult` con mensaje legible.

### 5.3 Persistencia — `AuthCookieSessionStore` + `drrAuthCookies.js`

Claves de cookie (prefijo `DrrWeb_`):

- Company token, Developer token, User token
- Nombres de usuario dev/API
- Nombre de empresa para mostrar

El JS trocea valores largos en varias cookies (límite del navegador ~4 KB). Blazor invoca `drrAuthCookies.get/set/remove` vía `IJSRuntime`.

Al cargar la página, `RestoreSessionFromCookiesAsync` rellena los campos y habilita el explorador si ambos tokens existen.

### 5.4 Bearer en llamadas de negocio — `DrrBearerTokenProvider.cs`

Según `DrrApiAuthMode` del endpoint (inferido del Swagger):

| Modo | Header Authorization |
|------|----------------------|
| `None` | Sin header |
| `Company` | Company token |
| `Developer` | Developer token |
| `DeveloperUser` | `{DeveloperToken}.{UserToken}` |
| `App` | Mensaje: requiere token de app manual |

Si falta un token, `DrrApiClient` devuelve resultado fallido **sin** llamar a la red (mensaje claro al usuario).

---

## 6. Cliente HTTP central — `DrrApiClient.cs`

Toda llamada API (explorador o servicios tipados) pasa por aquí.

**Pasos internos (`SendInternalAsync`):**

1. Arma path relativo + query (`QueryStringBuilder` — omite vacíos y el literal `"null"`).
2. Resuelve Bearer (`IDrrBearerTokenProvider` o **Bearer manual** del explorador).
3. Opcional: header `Idempotency-Key` (GUID) si el endpoint lo sugiere.
4. Adjunta body JSON si aplica (no en GET/HEAD).
5. `HttpClient` nombrado `DrrApi` → `SendAsync`.
6. Lee status, content-type y cuerpo completo.
7. Registra en `IActivityLog` (Info/Warn/Error según caso).

**Resultado:** `DrrApiOperationResult` con `Ok`, `HttpStatus`, `FullResponseBody`, `UserMessage`, etc.

Los servicios tipados (`EmpresaApiService`) usan `SendAndDeserializeAsync<T>` para convertir el JSON a `ApiResult<T>`.

---

## 7. Catálogo Swagger — `SwaggerCatalogService.cs`

- Descarga **una vez** `wwwroot/swagger/v1/swagger.json` (mismo origen que el WASM).
- Parsea `paths` → lista de `SwaggerOperationInfo` (método, ruta, tag, parámetros, body, modo auth).
- Cache en memoria (`_cache`) para no reparsear.
- `GetSchemaExampleJsonAsync` genera JSON de ejemplo desde `components/schemas` para rellenar el textarea del explorador.

---

## 8. Explorador de operaciones — `ApiOperationsExplorer.razor`

Layout de dos columnas dentro del modal:

**Izquierda:** filtro texto + filtro tag + lista de endpoints con `HttpMethodBadge` coloreado.

**Derecha (si hay endpoint seleccionado):**

1. Resumen del endpoint.
2. `<details>` Bearer manual opcional (`DrrSecretInput`).
3. Grid de parámetros query (valores solo si el usuario escribe algo usable).
4. Textarea body JSON (plantilla desde schema).
5. Botones Ejecutar / Ejemplo JSON.
6. Zona fija inferior: **`DrrApiResponsePanel`**.

**`ExecuteAsync`:**

- Construye `DrrApiCall` (método, path, query, body, `AuthMode`).
- Si hay Bearer manual no vacío → `SendAsync(call, manualBearer)`; si no → cookies automáticas.

---

## 9. Panel de respuesta — `DrrApiResponsePanel.razor`

Componente colapsable para cualquier `DrrApiOperationResult`.

**Encabezado (siempre visible):**

- Chevron expandir/colapsar.
- Título de sección.
- Badge HTTP (200, 404, etc.).
- **Si está colapsado y hay contenido:** iconos minimalistas (ojo = previsualizar, clipboard = copiar, tabla = grilla). Los clics **no** propagan al toggle gracias a `@onclick:stopPropagation`.
- Texto “Mostrar/Ocultar” en pantallas medianas+.

**Cuerpo expandido:**

- Vista previa truncada del JSON (600 caracteres).
- Botones completos con texto: Previsualizar, Copiar respuesta, Ver en grilla (`ShowGridButton`).

**Modales hijos:**

- `JsonResponsePreviewModal` — JSON indentado en modal grande.
- `JsonDataGridModal` — tabla (solo si `ShowGridButton` true, p. ej. explorador).

**Utilidades:** `ApiResponseTextFormatter` — prettify JSON, armar texto para portapapeles (`drrCopyToClipboard` en JS).

Al llegar una **respuesta nueva**, se resetea la clave interna y el panel vuelve a expandirse si `DefaultExpanded` es true.

---

## 10. Grilla JSON — pipeline de datos

### 10.1 Apertura — `JsonDataGridModal.razor`

1. Recibe `JsonBody` (cuerpo completo de la respuesta).
2. `JsonTabularDataParser.TryParse` busca un **array de objetos** en propiedades típicas (`data`, `items`, `results`, …) o en la raíz.
3. Construye `TabularDataSet`: columnas, filas, metadato `IsComplex` por columna.

### 10.2 Formato de celdas — `JsonGridCellFormatter.cs`

- Valores escalares → texto directo.
- Arrays/objetos → **resumen** legible en celda (ej. `3 ítems: campo1=valor | …`), no JSON crudo.
- Tooltip con detalle ampliado.

### 10.3 Columnas por defecto

- Orden preferido: id, código, nombre, precios, etc.
- Columnas **complejas** ocultas al inicio; el usuario las activa en el picker.

### 10.4 Interacción en grilla

- **Paginación:** 50 filas por página.
- **Redimensionar:** pointer en borde derecho del `<th>`.
- **Reordenar:** drag en encabezado.
- **Columnas:** abre `JsonGridColumnPickerModal` (checkboxes + drag en lista).

### 10.5 Persistencia — `JsonGridLayoutStore` + `drrJsonGrid.js`

Clave en `localStorage` derivada del título/contexto de la grilla.

Se guarda:

- Orden de columnas
- Anchos en píxeles
- Visibilidad por columna

**Cuándo se guarda:**

- Al cerrar el modal de columnas (botón Listo, X o backdrop) con `AutoSave: true`.
- Al cerrar la grilla principal (`OnGridModalCloseAsync`).

Al reabrir, `LoadAsync` restaura preferencias antes de pintar.

---

## 11. Modales y estado compartido

### `DrrModal.razor`

Modal Bootstrap controlado por `IsOpen` / `OnClose`:

- Backdrop opcional cierra.
- Muestra **Empresa activa** bajo el título si `ActiveCompanyState` tiene nombre.
- Se suscribe a `CompanyState.Changed` para refrescar si cambia el nombre.

Usado en: explorador de operaciones, grilla JSON, preview JSON.

### `ActiveCompanyState.cs`

Servicio scoped con `DisplayName` y evento `Changed`. Puente entre login (parseo JSON) y toda la UI que debe mostrar la empresa.

---

## 12. Componente `DrrSecretInput.razor`

Input reutilizable para secretos:

- `Value` / `ValueChanged` con `@bind-Value:event="oninput"`.
- Parámetros: `Placeholder`, `Autocomplete`, `Disabled`, `InputClass`, `WrapperClass`.
- Botón ojo alterna tipo `password` ↔ `text`.

Usado en login y Bearer manual del explorador.

---

## 13. Registro de actividad — `ActivityLogService`

- Almacena entradas en memoria y opcionalmente en almacenamiento del navegador (IndexedDB o similar según implementación).
- Categorías por operación (`Auth.TokenDeveloper`, `Explorer.GET.Producto`, …).
- **Nunca** debe loguear tokens en claro (convención en comentarios de `IActivityLog`).
- Página `/actividad` lista y permite limpiar.

---

## 14. JavaScript de apoyo (`wwwroot/js`)

| Archivo | Función |
|---------|---------|
| `drrAuthCookies.js` | get/set/remove cookies con troceo Base64 |
| `drrJsonGrid.js` | loadLayout / saveLayout en localStorage |
| (en `index.html`) | `drrCopyToClipboard` para copiar respuestas |

Blazor llama estas funciones con `IJSRuntime.InvokeVoidAsync` / `InvokeAsync`.

---

## 15. Diagrama: ejecutar un endpoint desde el explorador

```mermaid
sequenceDiagram
    participant U as Usuario
    participant E as ApiOperationsExplorer
    participant C as DrrApiClient
    participant B as DrrBearerTokenProvider
    participant S as Cookies/Session
    participant API as API DRR

    U->>E: Ejecutar
    E->>E: Armar DrrApiCall (query, body, AuthMode)
    alt Bearer manual vacío
        C->>B: GetBearerAsync(AuthMode)
        B->>S: LoadAsync tokens
        S-->>B: Developer + User
        B-->>C: Bearer compuesto
    else Bearer manual escrito
        C->>C: Usar texto del input
    end
    C->>API: HTTP request
    API-->>C: Status + JSON body
    C-->>E: DrrApiOperationResult
    E->>E: DrrApiResponsePanel muestra resultado
    U->>E: Ver en grilla (opcional)
    E->>E: JsonTabularDataParser + JsonDataGridModal
```

---

## 16. Diagrama: login y sesión

```mermaid
sequenceDiagram
    participant U as Usuario
    participant P as DrrAuthPanel
    participant A as DrrAuthService
    participant API as API DRR Auth
    participant Store as AuthCookieSessionStore
    participant Co as ActiveCompanyState

    U->>P: Obtener DeveloperToken
    P->>A: RequestDeveloperTokenAsync
    A->>API: POST TokenDeveloper + Bearer company
    API-->>A: JSON con token
    A-->>P: AuthOperationResult
    P->>Store: SaveAsync snapshot
    P->>Co: SetDisplayName si hay company en JSON
    U->>P: Obtener UserToken
    P->>A: RequestUserTokenAsync
    A->>API: POST TokenUser + Bearer developer
    API-->>P: UserToken
    P->>Store: SaveAsync
    Note over P: IsFullyAuthenticated = true
```

---

## 17. Servicios tipados (uso opcional)

`DrrApiCallFactory` arma llamadas GET con query desde objetos request (`EmpresaRequest`, `ProductoRequest`).

`EmpresaApiService` / `ProductoApiService` encapsulan rutas concretas; la página `/api-tipadas` las prueba sin pasar por el explorador visual.

Misma tubería HTTP que el explorador → mismos tokens y mismo logging.

---

## 18. Estilos (`wwwroot/css/app.css`)

Convenciones CSS con prefijo `api-`:

- `api-method-get`, `api-method-post`, … — colores Swagger en badges.
- `api-explorer-*` — layout fullscreen del modal explorador.
- `api-response-panel-*` — panel colapsable y botones compactos en barra.
- `api-json-grid-*` — tabla, resize, paginación.
- `api-column-picker-*` — modal flotante de columnas.
- `api-secret-toggle` — botón ojo en inputs secretos.

---

## 19. Configuración y despliegue

- **`wwwroot/appsettings.json`:** `DrrApi.BaseUrl` — URL base de la API.
- **CORS:** el WASM llama a otro origen (Azure); el servidor DRR debe permitir el origen donde se hospeda el cliente, o usar un proxy reverso en el mismo dominio.
- **Swagger:** actualizar `wwwroot/swagger/v1/swagger.json` cuando la API cambie; reiniciar/recargar la app para que `SwaggerCatalogService` recargue (cache en memoria hasta refresh de página).

---

## 20. Resumen en una frase por capa

| Capa | Una frase |
|------|-----------|
| **UI (Razor)** | Pantallas y modales; no hacen HTTP directo salvo inyección de servicios. |
| **Servicios** | Auth, cliente HTTP, catálogo, cookies, layout grilla, estado empresa. |
| **Infrastructure** | Funciones puras: JSON → tabla, formateo, query string, parseo auth. |
| **Models** | Contratos de datos entre capas. |
| **JS** | Cookies largas, localStorage de grilla, portapapeles. |
| **API DRR** | Fuente de verdad de negocio; autenticación Bearer según Swagger. |

---

## 21. Archivos clave (checklist para el video)

1. `Program.cs` — ensamblado de la app.
2. `Pages/Home.razor` — flujo usuario principal.
3. `Components/DrrAuthPanel.razor` — login.
4. `Components/DrrSecretInput.razor` — campos con ojo.
5. `Services/DrrAuthService.cs` + `AuthCookieSessionStore.cs` — tokens.
6. `Services/DrrApiClient.cs` + `DrrBearerTokenProvider.cs` — llamadas API.
7. `Components/ApiOperationsExplorer.razor` — explorador.
8. `Components/DrrApiResponsePanel.razor` — respuestas colapsables con acciones.
9. `Infrastructure/JsonTabularDataParser.cs` + `JsonDataGridModal.razor` — grilla.
10. `Components/JsonGridColumnPickerModal.razor` — configuración columnas.
11. `wwwroot/js/drrAuthCookies.js` + `drrJsonGrid.js` — persistencia navegador.
12. `DOCUMENTACION.md` — guía de usuario / mantenimiento corta.

---

*Última revisión alineada con: panel de respuesta colapsable con acciones, `DrrSecretInput`, guardado de layout al cerrar modales de grilla/columnas.*
