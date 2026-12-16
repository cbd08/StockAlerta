# Modelo de datos de StockAlerta

Una reserva corresponde a un producto y al usuario que la registró. El cliente queda identificado por su nombre dentro de la reserva. El MVP no necesita un padrón de clientes.

```mermaid
erDiagram
    Users ||--o{ Reservations : registra
    Products ||--o{ Reservations : incluye

    Users {
        uuid Id PK
        varchar Email UK
        text PasswordHash
        varchar Role
    }
    Products {
        uuid Id PK
        varchar Sku UK
        varchar Name
        int PhysicalStock
        int ReservedStock
        bigint Version
    }
    Reservations {
        uuid Id PK
        uuid ProductId FK
        uuid CreatedById FK
        varchar CustomerName
        varchar Channel
        int Quantity
        varchar Status
        timestamptz CreatedAt
        timestamptz ExpiresAt
        timestamptz ClosedAt "Nulo mientras está pendiente"
    }
```

## Cómo cambia el inventario

El disponible se calcula restando el reservado al físico. Para un producto con cinco unidades, estas son las dos formas de cerrar una reserva de tres.

| Operación | Físico | Reservado | Disponible | Versión |
| --- | ---: | ---: | ---: | ---: |
| Inicio | 5 | 0 | 5 | 1 |
| Reservar 3 | 5 | 3 | 2 | 2 |
| Si se confirma la venta | 2 | 0 | 2 | 3 |
| Si en cambio se cancela | 5 | 0 | 5 | 3 |

Una reserva empieza en `Pending` y termina en `Confirmed` o `Cancelled`. La fecha de vencimiento se guarda en UTC. Una reserva pendiente está vencida desde el instante en que se alcanza `ExpiresAt`. En ese punto se bloquea la confirmación y las unidades permanecen reservadas hasta la cancelación. La autorización para cancelar corresponde a la API.

## Qué protege cada capa

- El dominio valida la disponibilidad, la cantidad, el producto y el estado antes de cambiar el inventario. Cada cambio incrementa la versión del producto.
- EF Core comprueba la versión original al actualizar el producto. Si dos operaciones parten de la misma versión, solo una puede guardar el cambio. El estado de la reserva también se comprueba al cerrarla.
- La reserva y el aumento del stock reservado se guardan en una transacción. Si falla la segunda escritura, se revierte la primera. PostgreSQL comprueba que el stock reservado esté entre cero y el stock físico. Mantenerlo igual a la suma de las reservas pendientes depende de las operaciones de la aplicación.
- Las claves foráneas impiden borrar un producto o usuario que tenga reservas. El SKU y el correo normalizados son únicos. Los índices permiten filtrar por producto, canal y estado, y ordenar por fecha con el identificador como desempate.

## Verificación local

Desde `backend`, con el SDK .NET 10 y Docker en ejecución, ejecuta `dotnet test StockAlerta.slnx`. Las pruebas de inventario levantan PostgreSQL 16 en un contenedor temporal y aplican las migraciones. No requieren una base instalada en el equipo.
