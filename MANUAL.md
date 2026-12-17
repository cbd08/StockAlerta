# StockAlerta · Manual de usuario

StockAlerta te ayuda a saber cuántas unidades puedes ofrecer cuando vendes en tienda, por mensaje o por internet. Usa una reserva para apartar productos mientras esperas el pago.

**Elige una tarea** · [Entrar](#acceso) · [Consultar existencias](#inventario) · [Reservar](#reserva) · [Confirmar una venta](#venta) · [Cancelar](#cancelar) · [Resolver un aviso](#ayuda)

<a id="acceso"></a>
## 1. Entrar y elegir una cuenta

1. Abre [StockAlerta](http://127.0.0.1:8080) en el equipo donde se inició la demo. Si recibiste otra dirección de la tienda, usa esa dirección.
2. Para este recorrido, pulsa **Vendedor**. Se rellenan el correo y la contraseña de ejemplo.
3. Pulsa **Iniciar sesión**. Aparecerá **Resumen**.

| Cuenta de prueba | Correo | Contraseña | Qué puedes hacer |
| --- | --- | --- | --- |
| Vendedor | `vendedor@stockalerta.test` | `VentaDemo!2026` | Consultar existencias, crear reservas y confirmar ventas. |
| Administrador | `admin@stockalerta.test` | `AdminDemo!2026` | Lo mismo que el vendedor y, además, cancelar reservas. |

![Pantalla de acceso con los botones Administrador y Vendedor debajo del formulario](docs/capturas/01-acceso.png)

**Para salir o cambiar de cuenta**, pulsa el icono de salida junto a tu correo, abajo a la izquierda. En el celular abre **Menú** y toca **Cerrar sesión**. La sesión dura 30 minutos. Si vence, tendrás que entrar de nuevo.

## 2. Leer el resumen

La pantalla muestra el número de productos, las unidades disponibles y las reservas pendientes y vencidas. Pulsa una tarjeta para abrir su listado. **Productos** cuenta referencias distintas. **Unidades disponibles** suma lo que aún puedes ofrecer.

Pulsa la campana para revisar si hay reservas vencidas. El botón de flechas circulares actualiza los datos. En el menú lateral también puedes consultar **Guía rápida**.

![Resumen con las cuatro tarjetas, las reservas recientes y las alertas de stock](docs/capturas/02-resumen.png)

<a id="inventario"></a>
## 3. Comprobar si puedes vender un producto

1. Entra en **Inventario**. En el celular, abre primero el menú de la esquina superior izquierda.
2. Busca por nombre o **SKU**, el código que identifica el producto. Para seguir el ejemplo, escribe `CAB-001`.
3. Consulta la columna **Disponible** antes de prometerle unidades al cliente. Los totales de arriba corresponden a los productos que coinciden con tus filtros.

| Columna | Significado |
| --- | --- |
| Físico | Unidades que hay en la tienda, incluidas las apartadas. |
| Reservado | Unidades apartadas, incluidas las de reservas vencidas que aún no se cancelaron. |
| Disponible | Unidades físicas menos las reservadas. Es lo que puedes ofrecer ahora. |

El filtro **Stock bajo** muestra productos con una a tres unidades disponibles. **Agotados** muestra los que tienen cero. Puede haber unidades físicas y ninguna disponible.

![Inventario con código, existencias físicas, reservas y cantidad disponible por producto](docs/capturas/03-inventario.png)

<a id="reserva"></a>
## 4. Apartar dos cables para Ana

Ana pide dos cables USB-C por WhatsApp. Aún no ha pagado. Las cantidades del ejemplo corresponden a una demo recién iniciada. Si tu equipo ya la utilizó, revisa los valores actuales.

1. En la fila de **Cable USB-C**, código `CAB-001`, pulsa **Reservar**. También puedes pulsar **Nueva reserva** y seleccionar el producto.
2. Revisa el nombre del producto y la cantidad disponible. Si elegiste otro, pulsa **Cambiar**.
3. Escribe **Ana** en **Cliente**, indica **2** en **Cantidad** y elige **WhatsApp** como canal.
4. Elige una fecha y hora futuras según el acuerdo con Ana. La pantalla utiliza la hora local de tu dispositivo. No copies la fecha de la imagen.
5. Pulsa **Crear reserva** una vez. Espera el aviso de creación.

![Formulario de reserva para Ana con dos cables USB-C y el canal WhatsApp](docs/capturas/04-nueva-reserva.png)

**Comprueba el resultado.** En el inventario siguen figurando 22 cables físicos. Hay 2 reservados y quedan 20 disponibles. Elegir WhatsApp identifica el origen del pedido. Si necesitas escribirle a Ana, hazlo por separado.

![La fila CAB-001 muestra 22 físicos, 2 reservados y 20 disponibles](docs/capturas/08-apartado.png)

<a id="venta"></a>
## 5. Confirmar el pago y cerrar la venta

**Comprueba el pago por fuera de StockAlerta antes de confirmar.** Una venta confirmada no se puede deshacer desde la aplicación.

1. Abre **Reservas** y selecciona **Pendientes**.
2. Busca **Ana**. También puedes buscar por producto o código y filtrar por canal. Si hay varios pedidos del mismo cliente, revisa el producto, la cantidad y el vencimiento.
3. Pulsa la fila de Ana para abrir **Detalle de reserva**.

![Lista de pendientes con Ana, Cable USB-C, cantidad 2 y canal WhatsApp](docs/capturas/09-pendientes.png)

4. Pulsa **Confirmar venta**. Comprueba de nuevo que el mensaje indica **2 unidades**.
5. Si el pago está verificado, pulsa **Sí, confirmar**. Si necesitas revisar algún dato, pulsa **Volver**.
6. Busca la reserva en **Confirmadas** y revisa `CAB-001` en **Inventario**.

![Confirmación de pago y descuento de dos unidades para Ana](docs/capturas/06-confirmar.png)

| Momento | Físico | Reservado | Disponible |
| --- | ---: | ---: | ---: |
| Antes del pedido | 22 | 0 | 22 |
| Después de reservar | 22 | 2 | 20 |
| Después de confirmar | 20 | 0 | 20 |

Al confirmar, las unidades disponibles se mantienen en 20 porque ya se habían apartado para Ana.

<a id="cancelar"></a>
## 6. Liberar una reserva pendiente o vencida

Una reserva **vencida** ya no se puede confirmar. Sus unidades siguen apartadas para que el equipo pueda revisar si llegó el pago. La cancelación devuelve las unidades a la venta y no cambia la cantidad física.

1. Si estás como vendedor, pide al administrador que revise el pedido. En la demo, cierra sesión y entra con **Administrador**.
2. En **Reservas**, abre **Vencidas** y selecciona la reserva de **Rosa** para la cámara `CAM-001`. Si alguien ya la canceló, estará en **Canceladas**. También puedes practicar con una reserva nueva que siga pendiente.
3. Verifica con el equipo que corresponde liberar las unidades. Si hay dudas sobre un pago, detente y consulta antes de continuar.
4. Pulsa **Cancelar reserva**. Comprueba que son **2 unidades** y elige **Sí, cancelar**. Pulsa **Volver** si quieres conservar la reserva.
5. Busca a Rosa en **Canceladas**. En **Inventario**, la cámara sigue con 2 unidades físicas y ahora tiene 2 disponibles.

![Confirmación de la cancelación de las dos cámaras reservadas para Rosa](docs/capturas/10-cancelacion.png)

## 7. Trabajar desde el celular

Abre **Menú** para cambiar de sección. En **Reservas** toca el estado que quieras consultar y usa el selector de orden para revisar primero los vencimientos. La flecha invierte el orden. Toca una fila para ver sus acciones.

La demo local se publica en el mismo equipo donde se inició. Para probar el diseño móvil allí, reduce el ancho de la ventana del navegador.

<img src="docs/capturas/07-reservas-movil.png" alt="Vista móvil de reservas con filtros y ordenamiento" width="320">

<a id="ayuda"></a>
## 8. Qué hacer si aparece un aviso

### El inventario cambió

Puede que un compañero haya reservado o vendido unidades mientras completabas el pedido.

1. Pulsa **Actualizar stock**. Se conserva el nombre del cliente.
2. Revisa la nueva cantidad disponible. Ajusta la cantidad o pulsa **Cambiar** para elegir otro producto.
3. Si todavía puedes atender el pedido, vuelve a pulsar **Crear reserva**. Actualizar el stock por sí solo no registra el pedido.

![Aviso de inventario modificado con el botón Actualizar stock y el nombre de Elena conservado](docs/capturas/11-conflicto.png)

| Situación | Qué hacer |
| --- | --- |
| No aparece **Reservar** | Revisa **Disponible**. Si está en cero, elige otro producto o consulta las reservas que retienen unidades. |
| No encuentras un pedido | Abre **Todas**, elige **Todos los canales** y borra la búsqueda. Si venció, ya no figura en **Pendientes**. |
| La cantidad o la fecha no se aceptan | Usa un número entero entre 1 y las unidades disponibles. Elige una fecha y hora posteriores a la hora actual. |
| No aparece **Cancelar reserva** | Revisa el rol y el estado. Solo el administrador puede cancelar una reserva pendiente o vencida. |
| Ya no aparece **Confirmar venta** | Revisa si venció o se cerró. Si el cliente todavía desea comprar, verifica el pago y la disponibilidad con el administrador antes de crear otro pedido. |
| No sabes si se guardó el cambio | Actualiza el listado y busca el pedido antes de repetir la operación. Así evitas registrarlo dos veces. |
| No puedes iniciar sesión | Revisa el correo y la contraseña. Si se alcanzó el límite de intentos, espera un minuto. |
| La página no abre o falta conexión | Comprueba la dirección y tu conexión. Si usas la demo local, pide a quien la inició que verifique que sigue encendida. |

[Volver al inicio del proyecto](README.md)
