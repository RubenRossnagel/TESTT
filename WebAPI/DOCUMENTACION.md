# Documentación — cliente Web Blazor (API DRR)

Cliente **Blazor WebAssembly** (.NET 10) para autenticarse contra la [API DRR](https://drrsystemas4.azurewebsites.net/swagger/index.html) y ejecutar endpoints desde un explorador visual integrado.

---

## Flujo de la aplicación (pantalla única)

1. Abrir **`/`** (página principal `Home.razor`).
2. **Paso 1 — DeveloperToken** (sección colapsable): Company token, usuario dev, contraseña → *Obtener DeveloperToken*.
3. **Paso 2 — UserToken** (sección colapsable): usuario API, contraseña → *Obtener UserToken*.
4. Con ambos tokens en cookies → mensaje *Sesión lista* y botón **Ver operaciones API**.
5. **Cerrar sesión** en la cabecera de cada paso (developer limpia todo; usuario solo UserToken).
6. No hay menú lateral: todo el flujo vive en `/`.

Rutas legacy (`/login`, `/explorador-api`) redirigen a `/`.

---

## Mapa de rutas

| Ruta | Archivo | Uso |
|------|---------|-----|
| `/` | `Pages/Home.razor` | Login + modal explorador (pantalla principal) |
| `/actividad` | `Pages/Actividad.razor` | Log técnico (sin enlace en UI; URL manual) |
| `/api-tipadas` | `Pages/ApiTipadas.razor` | Pruebas con servicios C# tipados (opcional) |
| `/login`, `/explorador-api` | `Pages/Login.razor`, `ApiExplorer.razor` | Redirección a `/` |

---

## Interfaz principal

### Banner empresa activa

- `ActiveCompanyState` guarda el nombre parseado del JSON de login (`AuthResponseJsonParser`).
- Se muestra arriba en `Home.razor` y en la cabecera de **todos** los `DrrModal`.

### Login colapsable (`DrrAuthPanel` + `DrrCollapsibleSection`)

- Cada paso (Developer / User) es una sección con chevron.
- **Cerrar sesión** permanece visible en la cabecera aunque el cuerpo esté colapsado.
- Si el token ya existe (cookies), la sección **inicia colapsada**; si no, expandida.
- Campos secretos: `DrrSecretInput` (ojo mostrar/ocultar).
- Tras login: `DrrApiResponsePanel` debajo (sin grilla).

### Explorador (`ApiOperationsExplorer` dentro de `DrrModal`)

| Zona | Comportamiento |
|------|----------------|
| **Filtrar endpoints** | Colapsable: búsqueda + combo Tag |
| Lista endpoints | Scroll; badge de color por verbo HTTP |
| **Parámetros de consulta** | Colapsable al elegir un GET/endpoint con query |
| Bearer manual | `<details>` + `DrrSecretInput` |
| Cuerpo JSON | Textarea con ejemplo desde OpenAPI |
| Respuesta | `DrrApiResponsePanel` fijo abajo |

**Por defecto al abrir:** Tag **Producto** y **GET /Producto** (lista de productos) preseleccionados.

**Query vacíos:** no se envían `null` ni el texto `"null"`.

**Escape:** cierra el modal más reciente (pila `ModalEscapeStack` + `drrModalEscape.js`).

**Respuesta API:** panel colapsable; en barra colapsada: iconos Previsualizar / Copiar / Grilla.

---

## Grilla JSON (`Ver en grilla`)

| Característica | Detalle |
|----------------|---------|
| Origen datos | Array en `data`, `items`, `results`, etc. (`JsonTabularDataParser`) |
| Columnas | Escalares visibles al inicio; complejas (objetos/arrays) ocultas |
| Celdas anidadas | Resumen legible + tooltip con detalle |
| Paginación | 50 filas/página, columna `#` |
| Columnas UI | Modal flotante: checkboxes + reorden por arrastre |
| Resize / reorder | En encabezados de la tabla |
| Persistencia | `localStorage` vía `drrJsonGrid.js`; guarda al cerrar picker o grilla |

Archivos: `JsonDataGridModal.razor`, `JsonGridColumnPickerModal.razor`, `JsonGridLayoutStore.cs`.

---

## Componentes reutilizables

| Componente | Rol |
|------------|-----|
| `DrrAuthPanel` | Login dos pasos + respuestas auth |
| `DrrCollapsibleSection` | Bloque con cabecera chevron + `HeaderActions` |
| `DrrSecretInput` | Input password/token con ojo |
| `DrrModal` | Modal Bootstrap + empresa activa + registro Escape |
| `ModalEscapeHost` | Listener JS global de tecla Escape |
| `ApiOperationsExplorer` | Catálogo Swagger + ejecución HTTP |
| `HttpMethodBadge` | Badge coloreado por método |
| `DrrApiResponsePanel` | Respuesta HTTP colapsable + acciones |
| `JsonDataGridModal` | Grilla fullscreen |
| `JsonGridColumnPickerModal` | Picker de columnas flotante |
| `JsonResponsePreviewModal` | JSON formateado en modal |

---

## Servicios registrados (`Program.cs`)

| Interfaz | Implementación |
|----------|----------------|
| `IAuthSessionStore` | `AuthCookieSessionStore` |
| `IDrrAuthService` | `DrrAuthService` |
| `IDrrBearerTokenProvider` | `DrrBearerTokenProvider` |
| `IDrrApiClient` | `DrrApiClient` |
| `ISwaggerCatalogService` | `SwaggerCatalogService` |
| `IJsonGridLayoutStore` | `JsonGridLayoutStore` |
| `IActivityLog` | `ActivityLogService` |
| `IEmpresaApiService` / `IProductoApiService` | Servicios tipados opcionales |
| — | `ActiveCompanyState`, `ModalEscapeStack` (scoped) |

HttpClient **`DrrApi`** → base URL Azure. HttpClient del catálogo → origen WASM (`swagger.json`).

---

## Tokens HTTP

| Paso | Endpoint | Authorization |
|------|----------|-----------------|
| Company | `POST Auth/TokenDeveloper` | `Bearer {companyToken}` |
| Developer | `POST Auth/TokenUser` | `Bearer {developerToken}` |
| Negocio | Resto de API | `Bearer {developer}.{user}` |

Persistencia: cookies `DrrWeb_*` (`wwwroot/js/drrAuthCookies.js`).

---

## JavaScript (`wwwroot/js`)

| Archivo | Función |
|---------|---------|
| `drrAuthCookies.js` | Cookies con troceo para valores largos |
| `drrJsonGrid.js` | Layout de grilla en `localStorage` |
| `drrModalEscape.js` | `keydown` Escape → Blazor |
| `index.html` | `drrCopyToClipboard`, `drrScrollIntoView` |

---

## Configuración

- `wwwroot/appsettings.json` → `DrrApi:BaseUrl`
- `wwwroot/swagger/v1/swagger.json` → catálogo OpenAPI embebido
- Estilos: `wwwroot/css/app.css` (prefijo `api-`)

---

## CORS y despliegue

El WASM llama a otro origen (Azure). Si falla la red sin respuesta HTTP, revisar CORS en el servidor DRR o publicar un proxy en el mismo dominio del cliente.

---

## Ejecutar y depurar

| Situación | Acción |
|-----------|--------|
| Error `mscorlib.dll` en VS | **Ctrl+F5** o perfil `http-sin-depurar` en `launchSettings.json` |
| Desarrollo rápido | `dotnet run --project WebAPI` |
| Depuración WASM | VS con workload .NET 10 + Blazor |

---

## Documentación técnica completa (video / onboarding)

**`LOGICA_CODIGO.md`** — guion detallado: arquitectura, flujos, cada capa, diagramas Mermaid, índice de archivos y guía minuto a minuto para un video explicativo.

---

## Mantenimiento

1. Actualizar `swagger.json` si cambia la API.
2. Nuevos endpoints tipados: `Services/DrrApi/` + `DrrApiCallFactory`.
3. Estilos nuevos: clases `api-*` en `app.css`.
