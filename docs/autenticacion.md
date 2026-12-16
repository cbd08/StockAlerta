# Autenticación de StockAlerta

## Verificar los permisos

Desde la carpeta `backend`, con Docker y el SDK .NET 10, ejecuta:

```powershell
dotnet test StockAlerta.slnx --filter FullyQualifiedName~AuthenticationTests
```

Las pruebas levantan la API en memoria y un PostgreSQL 16 temporal. La prueba `Cancel_SellerGets403ThenAdministratorReleasesStockExactlyOnce` crea una reserva real, intenta cancelarla como vendedor y comprueba en la base que todo sigue igual. Después la cancela como administrador y verifica que un segundo intento no vuelva a liberar unidades.

## Probar una sesión desde Visual Studio

Para probar únicamente el backend en una base desechable, abre PowerShell en `backend`. La siguiente configuración es exclusiva para desarrollo local. El puerto 55432 debe estar libre.

```powershell
docker run --rm -d --name stockalerta-auth-demo -p 127.0.0.1:55432:5432 -e POSTGRES_DB=stockalerta -e POSTGRES_PASSWORD=solo-demo-local postgres:16-alpine
$env:ConnectionStrings__StockAlerta = "Host=127.0.0.1;Port=55432;Database=stockalerta;Username=postgres;Password=solo-demo-local"
$env:Demo__Enabled = "true"
dotnet run --project src/StockAlerta.API --launch-profile http
```

Una vez iniciada la API, abre [StockAlerta.API.http](../backend/src/StockAlerta.API/StockAlerta.API.http). Envía la solicitud de inicio de sesión y después la de consulta de sesión. El archivo lee el token de la respuesta anterior.

| Rol | Correo de ejemplo | Contraseña de ejemplo |
| --- | --- | --- |
| Administrador | admin@stockalerta.test | AdminDemo!2026 |
| Vendedor | vendedor@stockalerta.test | VentaDemo!2026 |

Al terminar, detén la API con Ctrl+C. Ejecuta `docker stop stockalerta-auth-demo` para descartar la base temporal y cierra esa ventana de PowerShell. La demo activa las migraciones y crea las dos cuentas si faltan. No uses estas opciones con datos reales.

## Contrato de la API

| Solicitud | Acceso y resultado |
| --- | --- |
| `POST /api/auth/login` | Recibe correo y contraseña. Devuelve `accessToken`, `expiresAt` y `user`. |
| `GET /api/auth/me` | Ambos roles pueden consultar el identificador, el correo y el rol de su sesión. |
| `POST /api/reservations/{id}/cancel` | Solo un administrador puede cancelar. Devuelve 204, 404 si no existe o 409 si ya se cerró o hubo un cambio concurrente. |

Las rutas protegidas esperan la cabecera `Authorization: Bearer <token>`. El servidor responde 401 si la sesión falta o es inválida y 403 si el rol carece de permiso. El inicio de sesión admite diez solicitudes por ventana de un minuto y dirección IP. Después devuelve 429.

## Configuración

- Las contraseñas se verifican con `PasswordHasher` de ASP.NET Core Identity. El rol procede del usuario almacenado en PostgreSQL.
- El JWT se firma con HS256 y dura 30 minutos. La API valida su firma, emisor, audiencia, vigencia e identidad. No hay renovación automática ni revocación inmediata. Un cambio de rol se refleja en un token nuevo.
- En desarrollo se genera una clave temporal por arranque si falta `Jwt__SigningKey`. Fuera de desarrollo es obligatoria una clave aleatoria de al menos 32 bytes en Base64, suministrada mediante configuración externa. No publiques la clave ni tokens en el repositorio.
- La API necesita `ConnectionStrings__StockAlerta` para consultar PostgreSQL. `Demo__Enabled` está desactivado por defecto y solo se admite en `Development`.
