# StockAlerta

**Reservas de inventario para tiendas que venden por varios canales.** El equipo puede apartar unidades mientras espera el pago, confirmar la venta o liberar el stock si el pedido se cancela.

[Manual con capturas](MANUAL.md) · [Evidencia de los ocho requisitos](#evidencia) · [Pruebas](#pruebas) · [Uso de IA](#uso-de-ia)

## Ejecutar la demo

Con Docker Desktop en modo de contenedores Linux o Docker Engine con Compose, abre una terminal en la raíz del repositorio y ejecuta este comando.

```sh
docker compose up --build
```

Abre [StockAlerta en http://127.0.0.1:8080](http://127.0.0.1:8080) cuando los tres servicios estén listos. La primera ejecución descarga imágenes y dependencias. Docker se encarga de compilar la aplicación y preparar la base. No hace falta instalar .NET, Node.js ni PostgreSQL para usar la demo.

| Cuenta | Correo | Contraseña de demostración |
| --- | --- | --- |
| Vendedor | `vendedor@stockalerta.test` | `VentaDemo!2026` |
| Administrador | `admin@stockalerta.test` | `AdminDemo!2026` |

Pulsa el botón de un rol para rellenar sus credenciales y luego **Iniciar sesión**. La base nueva incluye 12 productos, 3 reservas y las 2 cuentas. Para ver el caso más interesante, busca **CAM-001** en Inventario. Hay dos cámaras en la tienda y ninguna disponible. La reserva de Rosa venció, pero sigue reteniendo las dos unidades hasta que un administrador la cancele.

![Resumen de StockAlerta con indicadores, reservas recientes y alertas de stock](docs/capturas/02-resumen.png)

## El problema

Un vendedor promete por WhatsApp las últimas unidades de un producto mientras otro atiende en el mostrador. Si la hoja de cálculo solo se actualiza al cobrar, ambos pueden ofrecer las mismas unidades. Si se descuentan al recibir el mensaje, queda por aclarar qué ocurrió con los pedidos sin pago. Para resolverlo, el equipo tiene que revisar conversaciones, contar existencias y, a veces, renegociar una venta.

La propuesta concentra esa decisión en la reserva. Distingue **cuántas unidades hay, cuántas se prometieron y cuántas se pueden ofrecer**. La lista de vencidas identifica compromisos que necesitan revisión. Se conserva el apartado hasta que el administrador decida liberarlo, por ejemplo si antes debe verificar una transferencia recibida fuera de la aplicación.

### Alcance del MVP

- **Incluido.** Dos roles, resumen de existencias, alertas de stock, búsquedas y reservas de un producto por operación. Ambos roles crean y confirman. Solo el administrador cancela. El equipo registra el canal y el nombre del cliente manualmente.
- **Para después.** Pedidos con varios productos, altas y reposiciones de catálogo, sincronización con WhatsApp o comercio electrónico, cobros, notificaciones externas, liberación programada y reportes históricos. El MVP no valida pagos ni envía mensajes a clientes.

## Decisiones técnicas

| Decisión | Motivo y consecuencia |
| --- | --- |
| Una API ASP.NET Core 10 en capas | El [dominio](backend/src/StockAlerta.Domain/Entities) decide los cambios de stock. [Aplicación](backend/src/StockAlerta.Application/Services/ReservationService.cs) coordina el caso de uso. [Infraestructura](backend/src/StockAlerta.Infrastructure/Persistence) guarda los cambios. La [API](backend/src/StockAlerta.API/Controllers) controla la identidad, los permisos y la respuesta HTTP. |
| Stock reservado almacenado y disponible calculado | La lectura del inventario evita sumar reservas por producto. Cada escritura debe mantener el contador y la reserva en la misma transacción. PostgreSQL impide que la cantidad reservada sea negativa o exceda la física. |
| Versión optimista | El cliente envía la versión que leyó. Se comprueba al entrar y EF Core vuelve a comprobarla al escribir. Ante un conflicto, la interfaz conserva el formulario y exige revisar el stock antes de reenviar. |
| Fechas UTC y reloj inyectable | Se guarda el instante en UTC, se muestra en hora local y se prueba el límite exacto del vencimiento. Una pendiente está vencida cuando llega o pasa su hora límite. |
| React y TypeScript con consultas en el servidor | Las páginas traen solo los campos necesarios. El cliente actualiza las vistas después de escribir y consulta periódicamente mientras la pestaña está activa. El servidor decide si la operación sigue siendo válida. |

Consulta el [diagrama de datos](docs/modelo-datos.md) y los contratos de [autenticación](docs/autenticacion.md), [inventario](docs/inventario.md) y [reservas](docs/reservas.md).

## Evidencia

| Punto del núcleo | Dónde se demuestra | Qué comprobar |
| --- | --- | --- |
| 1. Transacción en dos tablas | [StockAlertaDbContext.SaveNewReservationAsync](backend/src/StockAlerta.Infrastructure/Persistence/StockAlertaDbContext.cs) · [InventoryTests](backend/tests/StockAlerta.IntegrationTests/InventoryTests.cs) | `MissingSeller_OnSecondWrite_RollsBackProductAndReservation` comprueba que se actualizó el producto, fuerza una clave foránea inválida al insertar la reserva y relee desde otro contexto. Se recuperan el stock y la versión originales y no queda la reserva. |
| 2. Concurrencia optimista | [Product.Version](backend/src/StockAlerta.Domain/Entities/Product.cs) · [ReservationConcurrencyTests](backend/tests/StockAlerta.IntegrationTests/ReservationConcurrencyTests.cs) | Dos vendedores llegan a la escritura con la misma versión. Solo uno obtiene 201. El otro recibe 409 y queda una sola reserva. |
| 3. Listado sin N+1 | [ReservationReader](backend/src/StockAlerta.Infrastructure/Persistence/ReservationReader.cs) · [SqlCounter](backend/tests/StockAlerta.IntegrationTests/SqlCounter.cs) · [ReservationQueryTests](backend/tests/StockAlerta.IntegrationTests/ReservationQueryTests.cs) | El filtro, la ordenación y la paginación se aplican en PostgreSQL. Para 1 y 50 reservas de productos distintos se ejecutan dos comandos en ambos casos, uno de conteo y otro para la página con sus productos. |
| 4. Validación uniforme | [Program.cs](backend/src/StockAlerta.API/Program.cs) · [ReservationsController](backend/src/StockAlerta.API/Controllers/ReservationsController.cs) · [ReservationApiTests](backend/tests/StockAlerta.IntegrationTests/ReservationApiTests.cs) | `InvalidRequests_ReturnFieldErrorsWithoutWritingStock` verifica Problem Details, estado HTTP, un solo objeto `errors`, los campos afectados y el inventario intacto. |
| 5. Dos roles y acción protegida | [Autorización en el controlador](backend/src/StockAlerta.API/Controllers/ReservationsController.cs) · [AuthenticationTests](backend/tests/StockAlerta.IntegrationTests/AuthenticationTests.cs) | `Cancel_SellerGets403ThenAdministratorReleasesStockExactlyOnce` verifica el 403 del vendedor, el 204 del administrador y el 409 al repetir la cancelación. |
| 6. Migraciones versionadas | [Migración inicial](backend/src/StockAlerta.Infrastructure/Persistence/Migrations/20261216233914_InitialInventory.cs) · [Inicialización de la demo](backend/src/StockAlerta.API/DemoData.cs) | Al arrancar con un volumen vacío, EF Core aplica la migración con tablas, claves, restricciones e índices. |
| 7. Mismo motor en pruebas | [PostgresFixture](backend/tests/StockAlerta.IntegrationTests/PostgresFixture.cs) · [DemoApi](backend/tests/StockAlerta.IntegrationTests/DemoApi.cs) | Testcontainers inicia PostgreSQL 16, aplica las migraciones y proporciona la conexión a la API de prueba. |
| 8. Un solo comando | [Compose](docker-compose.yml) · [Dockerfile de la API](backend/Dockerfile) · [Dockerfile web](frontend/Dockerfile) · [Nginx](frontend/nginx.conf) | PostgreSQL inicia primero. La API prepara el esquema y la demo. Nginx sirve la web y redirige `/api/` cuando la API está lista. |

## Pruebas

### Backend

Con Docker en ejecución y el SDK de .NET 10 instalado, el comando se ejecuta desde la raíz.

```sh
cd backend
dotnet test StockAlerta.slnx -c Release
```

La batería incluye **38 casos**. Para repetir solo las pruebas de concurrencia y conteo SQL de reservas, usa este filtro desde `backend`.

```sh
dotnet test StockAlerta.slnx -c Release --filter "FullyQualifiedName~ReservationConcurrencyTests|FullyQualifiedName~ReservationQueryTests"
```

### Navegador

Las [cuatro pruebas de Playwright](frontend/tests/stockalerta.spec.ts) crean reservas y cambian el inventario. Ejecútalas sobre una demo de prueba recién iniciada. Con Node.js 22.20 y Chrome instalados, ejecuta estos comandos en otra terminal de PowerShell desde la raíz.

```powershell
cd frontend
npm ci
$env:E2E_URL = "http://127.0.0.1:8080"
$env:PW_CHANNEL = "chrome"
npm run test:e2e
```

Los escenarios cubren filtros y sesión, confirmación por un vendedor, cancelación en pantalla móvil y recuperación de un conflicto entre dos sesiones. La [guía del frontend](docs/frontend.md) incluye la alternativa con Chromium y el servidor de desarrollo.

## Operar la demo

- **Segundo plano.** Ejecuta `docker compose up --build -d --wait`. Verifica los tres servicios con `docker compose ps` o consulta [la ruta de salud](http://127.0.0.1:8080/health). Para diagnosticar el arranque usa `docker compose logs --tail=80`.
- **Reinicio.** En primer plano, detén el proceso con Ctrl+C. `docker compose down` retira los contenedores y conserva el volumen `pgdata`. Al recrearlos permanecen las reservas. Si se reinicia la API, vuelve a iniciar sesión.
- **Puerto ocupado.** Crea un archivo `.env` junto a `docker-compose.yml` con `STOCKALERTA_PORT=8090` y abre [el puerto alternativo](http://127.0.0.1:8090). Ajusta también `E2E_URL` si ejecutas las pruebas de navegador.
- **Entorno local.** Solo se publica la web en la dirección de bucle local. La demo usa HTTP, cuentas de ejemplo y una clave JWT temporal. Si quieres cambiar la contraseña interna de PostgreSQL, define `STOCKALERTA_DB_PASSWORD` en el archivo `.env` antes de crear el volumen. No publiques ese archivo.

## Uso de IA

Se usaron **ChatGPT y Codex de OpenAI** para definir el alcance de la idea, estructurar el plan, generar y revisar código del backend y del frontend, preparar pruebas, configurar Docker Compose, ejecutar comprobaciones y redactar la documentación. Las capturas proceden de la aplicación en ejecución con datos ficticios.

**Ejemplo de una corrección técnica.** La primera propuesta de configuración de Problem Details agregaba un objeto `errors` vacío incluso cuando ASP.NET Core ya incluía los errores por campo. La prueba de inicio de sesión inválido detectó dos propiedades con el mismo nombre. Se ajustó [la configuración](backend/src/StockAlerta.API/Program.cs) para agregar el objeto solo si la respuesta no es `HttpValidationProblemDetails`. La prueba [InvalidFields_ReturnOneValidationProblemWithBothErrors](backend/tests/StockAlerta.IntegrationTests/AuthenticationTests.cs) comprueba que un único objeto conserva los dos campos.

**Revisión personal.** Retiré comentarios propuestos por la IA que repetían lo que ya expresaban los nombres de métodos y el código, por ejemplo en el flujo de reserva y en la inicialización de la API.
