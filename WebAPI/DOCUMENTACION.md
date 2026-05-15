# Documentación — cliente Web Blazor (API DRR)

Cliente Blazor WebAssembly para autenticación y exploración de la [API DRR](https://drrsystemas4.azurewebsites.net/swagger/index.html).

## Flujo de la aplicación (una sola pantalla)

1. Abrir **`/`** (página principal).
2. **Paso 1:** Company token + usuario desarrollador → *Obtener DeveloperToken*.
3. **Paso 2:** Usuario API → *Obtener UserToken*.
4. Cuando ambos tokens están listos, aparece **Ver operaciones API** (modal casi a pantalla completa).
5. **Cerrar sesión** en cada tarjeta de login (developer borra ambos tokens; usuario solo el UserToken).

No hay menú de navegación: el flujo obliga login antes del catálogo.

Rutas legacy (`/login`, `/explorador-api`) redirigen a `/`.

## Mapa de rutas

| Ruta | Uso |
|------|-----|
| `/` | Login + botón operaciones (principal) |
| `/actividad` | Log de llamadas |
| `/login`, `/explorador-api` | Redirección a `/` |
| `/api-tipadas` | Pruebas con servicios C# (opcional) |

## Explorador de operaciones (modal)

- Modal `modal-fullscreen-lg-down` con lista de endpoints a altura completa en la columna izquierda.
- Catálogo: `wwwroot/swagger/v1/swagger.json`.
- **Colores por verbo HTTP** (estilo Swagger): GET azul, POST verde, PUT naranja, PATCH turquesa, DELETE rojo.
- Parámetros query en rejilla compacta; **cajas vacías por defecto** (no se envía `null` ni el texto `"null"`).
- **Bearer manual** dentro de `<details>` (oculto por defecto), con campo secreto y botón de ojo.
- Cuerpo JSON con plantilla desde schema; multipart no soportado en el explorador.
- Al abrir el explorador: filtro **Producto** y endpoint **GET /Producto** (lista de productos) preseleccionados.
- Tras ejecutar: panel de respuesta colapsable con vista previa inline al expandir.
- **Escape** cierra el modal superior (explorador, grilla, columnas, vista previa JSON); con modales anidados cierra primero el más reciente.
- **Acciones siempre disponibles:** Previsualizar, Copiar respuesta y Ver en grilla (iconos minimalistas en la barra colapsada; botones completos al expandir).
- Banner **Empresa activa** en la página y en la cabecera de **todos los modales** (`ActiveCompanyState` + `DrrModal`).

## Grilla de respuesta JSON (`Ver en grilla`)

- Extrae el array de objetos desde `data`, `items`, etc. (`JsonTabularDataParser`).
- **Columnas escalares** visibles por defecto (id, código, nombre, precios…); columnas con **arrays/objetos** (p. ej. `presentaciones`) ocultas al inicio — actívelas con **Columnas**.
- Celdas anidadas se **resumen** (no JSON crudo en la tabla). El JSON completo queda en el **tooltip** al pasar el mouse.
- Paginación de **50 filas** por página; columna **#** con numeración.
- Modal **pantalla completa** (`modal-fullscreen`): la grilla ocupa todo el alto disponible.
- Botón **Columnas** abre un **modal flotante** para marcar columnas visibles y reordenarlas (arrastre con grip).
- **Redimensionar columnas** en la grilla: borde derecho del encabezado.
- **Reordenar columnas** en la grilla o en el modal de columnas.
- **Layout guardado** en `localStorage` (orden, anchos, visibilidad); se persiste al cerrar el modal de columnas o la grilla.

Archivos: `JsonGridColumnPickerModal.razor`, `JsonDataGridModal.razor`, `JsonGridLayoutStore.cs`, `wwwroot/js/drrJsonGrid.js`.

## Componentes reutilizables

| Componente | Rol |
|------------|-----|
| `DrrAuthPanel` | Login developer + user; cerrar sesión por paso |
| `DrrSecretInput` | Input password/token con botón ojo mostrar/ocultar |
| `DrrModal` | Modal Bootstrap (`IsOpen`, `Title`, `OnClose`, `SizeClass`, clases de cuerpo/dialog) |
| `ApiOperationsExplorer` | Listado y ejecución de endpoints |
| `HttpMethodBadge` | Badge de método con color |
| `DrrApiResponsePanel` | Respuesta HTTP colapsable; acciones en barra colapsada |
| `JsonDataGridModal` | Grilla tabular de JSON API |
| `JsonResponsePreviewModal` | Vista previa JSON formateado |
| `ActiveCompanyState` | Nombre de empresa activa (banner + modales) |

## Campos secretos (token / contraseña)

`DrrSecretInput` se usa en:

- Company token y contraseñas del login (`DrrAuthPanel`).
- Bearer manual del explorador (`ApiOperationsExplorer`).

El botón con icono `bi-eye` / `bi-eye-slash` alterna entre `type="password"` y `type="text"`.

## Capa de servicios (SOLID)

- `IDrrApiClient` — HTTP único, log, Bearer, Idempotency-Key.
- `IDrrBearerTokenProvider` — tokens desde cookies.
- `ISwaggerCatalogService` — catálogo OpenAPI.
- `IEmpresaApiService` / `IProductoApiService` — llamadas tipadas (opcional).
- `ActiveCompanyState` — nombre de empresa en sesión (compartido UI/modales).

## Tokens

- Company → `POST Auth/TokenDeveloper`
- Developer → `POST Auth/TokenUser`
- Negocio → `Bearer {Developer}.{User}` en cookies (`drrAuthCookies.js`)

## Configuración

`wwwroot/appsettings.json` → `DrrApi:BaseUrl`

## CORS

Peticiones desde el navegador; si falla la red, revisar CORS en el servidor DRR o un proxy en el mismo origen.

## Documentación de lógica interna

Para un recorrido completo del código (flujos, capas, persistencia, grilla JSON), ver **`LOGICA_CODIGO.md`**.

## Ejecutar y depurar

- **Recomendado si Visual Studio falla con `mscorlib.dll`:** perfil **`http-sin-depurar`** o **Iniciar sin depurar** (Ctrl+F5). También: `dotnet run --project WebAPI` desde terminal.
- **Depuración WASM (F5):** requiere Visual Studio actualizado con soporte **.NET 10** y workload *ASP.NET y desarrollo web*. Si el depurador no carga metadatos, cerrar VS, borrar carpetas `bin` y `obj`, ejecutar `dotnet clean` y volver a abrir.
- Para depurar lógica Blazor sin VS: herramientas del navegador (F12) y `Console.WriteLine` / registro de actividad en la app.

## Mantenimiento

1. Actualizar `swagger.json` si cambia la API.
2. Añadir servicios tipados en `Services/DrrApi/` siguiendo `EmpresaApiService`.
3. Estilos del explorador en `wwwroot/css/app.css` (clases `api-method-*`).
