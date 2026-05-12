# Documentación — cliente Web Blazor (API DRR)

Este archivo describe la web por **sectores**, el flujo de autenticación, la configuración y cómo usar el **registro de actividad** para depurar y mejorar la integración. Puedes actualizarlo cuando añadas pantallas o servicios.

## Mapa del sitio (sectores)

| Ruta | Sector | Propósito |
|------|--------|-----------|
| `/` | **Inicio** | Punto de entrada y enlaces rápidos. |
| `/login` | **Login API** | Flujo en dos pasos: `TokenDeveloper` (Bearer company) y `TokenUser` (Bearer developer). Tras cada llamada se puede desplegar **Respuesta HTTP completa de la API** (estado, Content-Type y cuerpo íntegro) y copiarla al portapapeles. |
| `/actividad` | **Registro de actividad** | Lista cronológica (más reciente primero) de movimientos, advertencias y errores; persistencia en `localStorage`. |

**Futuro:** añade aquí nuevas rutas (`/productos`, etc.) y una línea por sector.

## API y documentación oficial

- **Swagger UI:** [https://drrsystemas4.azurewebsites.net/swagger/index.html](https://drrsystemas4.azurewebsites.net/swagger/index.html) (DRR Api V4).
- **Base HTTP** usada por esta app: configurable en `wwwroot/appsettings.json` → `DrrApi:BaseUrl` (por defecto `https://drrsystemas4.azurewebsites.net`).

## Flujo de tokens (resumen)

1. **CompanyToken** — lo emite DRR; va en `Authorization: Bearer {CompanyToken}` al llamar `POST /Auth/TokenDeveloper` con cuerpo `{ "user", "pwd", "usePublicLogin" opcional }`.
2. **DeveloperToken** — respuesta del paso anterior; va en `Authorization: Bearer {DeveloperToken}` en `POST /Auth/TokenUser` con el mismo tipo de cuerpo.
3. **Llamadas al resto de endpoints** — `Authorization: Bearer {DeveloperToken}.{UserToken}` (un solo header, ambos tokens separados por un punto).

Este cliente **no almacena** los tokens en `localStorage`; solo el **registro de actividad** (sin volcar secretos completos en los mensajes de éxito).

## Configuración

- **Archivo:** [wwwroot/appsettings.json](wwwroot/appsettings.json).
- **Clave:** `DrrApi:BaseUrl` — URL sin barra final al final del valor en JSON; el código normaliza y añade `/` al `HttpClient`.

**Seguridad:** no subas a git tokens reales ni contraseñas. Si necesitas valores locales distintos, usa un `appsettings.Development.json` (opcional) o variables de entorno según cómo despliegues el host.

## Cookies de sesión (esta app)

- **Qué se guarda:** company token, DeveloperToken, UserToken, nombres de usuario desarrollador y usuario API. **No** se guardan contraseñas.
- **Dónde:** cookies de **primer nivel** del origen donde se sirve el WASM (mismo sitio que la página), vía [wwwroot/js/drrAuthCookies.js](wwwroot/js/drrAuthCookies.js). Valores largos se trocean y codifican en Base64 por el límite ~4KB por cookie.
- **Vigencia:** por defecto 7 días (`AuthCookieSessionStore.CookieDays`).
- **Menú Sesión:** *Cerrar sesión usuario API* borra solo UserToken y usuario API; *Cerrar sesión desarrollador* borra toda la cadena (empresa + dev + usuario); *Cerrar toda la sesión* equivale a limpiar todo lo anterior.
- **Nota:** la API DRR en Azure sigue usando **Bearer** en las peticiones HTTP; estas cookies **no** se envían automáticamente a `drrsystemas4.azurewebsites.net` (otro dominio). Sirven para que la SPA recuerde tus tokens al recargar o volver más tarde.

## CORS (muy importante en Blazor WASM)

Las peticiones salen del **navegador** hacia el dominio de la API. Si el servidor DRR no incluye tu origen (por ejemplo `https://localhost:7xxx` en desarrollo) en la política CORS, el navegador bloqueará la respuesta aunque la API responda bien.

**Síntomas:** fallo de red en el cliente, mensajes en la consola del navegador sobre CORS, y entradas en el registro de actividad con error de red o sin cuerpo útil.

**Siguiente escalón si no puedes cambiar CORS en el servidor:** proxy/BFF en el mismo origen que sirve el WASM.

## Registro de actividad — cómo interpretarlo

- **Categoría `Auth.TokenDeveloper` / `Auth.TokenUser`:** traza inicio de solicitud, éxito (solo longitud del token, no el valor) o fallo HTTP con fragmento de respuesta truncado.
- **Errores de red:** suelen indicar CORS, DNS, certificado o que la URL base es incorrecta.
- **HTTP 401/403:** revisar tokens o credenciales; el cuerpo de error (si existe) aparece en el detalle o en la alerta de la UI.
- **“Respuesta 200 sin token reconocible”:** el formato del cuerpo no coincide con lo esperado. El cliente intenta texto plano, JSON string, objeto con `token` / `access_token` (cualquier mayúsculas), propiedades que contengan `token`, objeto anidado en `data` (string u objeto), y quita un prefijo `Bearer ` si viniera en el cuerpo. En el registro verás **Content-Type** y el cuerpo truncado para ajustar `TokenResponseReader` si hiciera falta.

**Persistencia:** clave `localStorage` `drr_webapi_activity_log`. Botón **Limpiar registro** borra memoria y esa clave.

## Estructura de código (convenciones)

- `Configuration/` — opciones enlazadas a configuración (`DrrApiOptions`).
- `Models/` — DTOs (`TokenRequest`, `ActivityLogEntry`).
- `Services/Abstractions/` — interfaces (`IActivityLog`, `IDrrAuthService`) para aplicar **SOLID** (dependencias hacia abstracciones).
- `Services/` — implementaciones (`ActivityLogService`, `DrrAuthService`, utilidades internas como `TokenResponseReader`).
- `Pages/` — rutas Blazor.
- `Layout/` — `MainLayout` con navegación Bootstrap.

**HttpClient:** el cliente por defecto sigue apuntando al **origen de la app**; la API DRR usa el cliente nombrado `DrrApi` vía `IHttpClientFactory` para no mezclar bases de URL.

## Retroalimentación para el asistente / mantenimiento

Al ampliar la app:

1. Actualiza la tabla **Mapa del sitio** arriba.
2. Si cambia el contrato de auth, actualiza **Flujo de tokens** y los comentarios en `DrrAuthService`.
3. Tras un bug resuelto gracias al log, puedes añadir una línea en **Registro de actividad — cómo interpretarlo** con el patrón detectado.
