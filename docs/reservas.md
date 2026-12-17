# Reservas

## Probar el flujo

Arranca la [demo local](autenticacion.md) y abre [StockAlerta.API.http](../backend/src/StockAlerta.API/StockAlerta.API.http). Las operaciones cambian el inventario de esa demo.

1. Ejecuta **Sesión de vendedor** y **Producto disponible para reservar**. La segunda solicitud busca el cable USB-C y guarda su identificador y versión.
2. Ejecuta **Crear reserva**. Recibirás un 201 con el identificador y la dirección del detalle en la cabecera `Location`. La fecha se calcula para el día siguiente con la [variable de fecha de Visual Studio](https://learn.microsoft.com/en-us/aspnet/core/test/http-files?view=aspnetcore-10.0#predefined-variables).
3. Ejecuta **Detalle de la reserva** y **Stock tras la operación**. En una demo recién creada, el cable tiene 22 unidades físicas, 2 reservadas y 20 disponibles.
4. Para completar la venta, ejecuta **Confirmar reserva**. El inventario queda en 20 físicas, 0 reservadas y 20 disponibles.
5. Para probar una cancelación, consulta de nuevo el producto y crea otra reserva. Ejecuta **Cancelar como vendedor** y comprueba el 403. Ejecuta **Sesión de administrador** y **Cancelar como administrador**. Las unidades vuelven a estar disponibles. No se descuenta stock físico.

La cámara CAM-001 sirve para comprobar el vencimiento sin esperar. Ejecuta **Reservas vencidas**. La cámara tiene dos unidades físicas y ninguna disponible hasta que el administrador cancele la reserva. El estado vencido se calcula al consultar y no requiere una tarea en segundo plano.

## Contrato de la API

| Solicitud | Permiso | Respuesta correcta |
| --- | --- | --- |
| `GET /api/reservations` | Ambos roles | 200 con páginas y datos de cada producto |
| `GET /api/reservations/{id}` | Ambos roles | 200 con el detalle |
| `POST /api/reservations` | Ambos roles | 201 con el identificador |
| `POST /api/reservations/{id}/confirm` | Ambos roles | 204 |
| `POST /api/reservations/{id}/cancel` | Administrador | 204 |

Para crear una reserva envía `productId`, `productVersion`, `customerName`, `channel`, `quantity` y `expiresAt` (fecha futura en ISO 8601 con zona horaria). Copia el valor de `version` del inventario en `productVersion`. La API identifica al usuario mediante el JWT y guarda las fechas en UTC.

### Consultas

- `status` acepta `all`, `pending`, `expired`, `confirmed` o `cancelled`. Las pendientes excluyen las vencidas.
- `productId` selecciona un producto. `channel` busca un canal completo. `search` busca parte del nombre del cliente, nombre del producto o SKU.
- `sortBy` admite `createdAt`, `expiresAt`, `productName`, `quantity`, `customerName` o `channel`. El orden predeterminado es por creación descendente, con el identificador como desempate.
- `direction` admite `asc` y `desc`. La primera página es `page=1`. El tamaño predeterminado es 10 y el máximo es 100.

### Errores y concurrencia

Los errores usan Problem Details. Consulta `errors` para ver problemas por campo. Un 400 indica datos inválidos, un 401 requiere una sesión válida, un 403 indica que falta permiso y un 404 indica que el recurso no existe.

Ante un 409 por `ProductVersion`, vuelve a consultar el producto y revisa el disponible antes de decidir si reservas de nuevo. Un 409 por `Quantity` indica stock insuficiente. Las reservas cerradas tampoco admiten un segundo cierre. Si una reserva venció, solo se permite cancelarla.

## Pruebas reproducibles

Desde `backend`, con Docker en ejecución, usa `dotnet test StockAlerta.slnx --filter FullyQualifiedName~Reservation`.

| Escenario | Prueba |
| --- | --- |
| Fallo de la segunda escritura y reversión de la primera | `InventoryTests.MissingSeller_OnSecondWrite_RollsBackProductAndReservation` |
| Dos vendedores reservan la última unidad al mismo tiempo | `ReservationConcurrencyTests.TwoSellersAtSameVersion_OneGets201AndTheOther409` |
| Dos comandos SQL para 1 y 50 reservas con productos distintos | `ReservationQueryTests.FilteredHttpList_UsesTwoSqlCommandsWithOneAndFiftyDistinctProducts` |
| Vencimiento, 403 y liberación por el administrador | `ReservationApiTests.AtExpiry_StockStaysHeldUntilAdministratorCancels` |
| Campos inválidos y stock sin cambios | `ReservationApiTests.InvalidRequests_ReturnFieldErrorsWithoutWritingStock` |
