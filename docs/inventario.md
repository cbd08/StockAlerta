# Consultar el inventario

Inicia la [demo local](autenticacion.md) y abre [StockAlerta.API.http](../backend/src/StockAlerta.API/StockAlerta.API.http) en Visual Studio. Envía la solicitud de sesión del vendedor y luego la de inventario. La solicitud de detalle reutiliza el identificador del primer producto de esa página. Un administrador tiene los mismos permisos de lectura.

## Ejemplo

`GET /api/products?search=teclado&sortBy=availableStock&direction=desc&pageSize=1`

Con los datos iniciales hay dos coincidencias. La primera página contiene el teclado compacto y la segunda, el mecánico. En ambas páginas, `summary` refleja los dos productos juntos, con 17 unidades físicas, 3 reservadas y 14 disponibles.

| Parámetro | Opciones | Valor inicial |
| --- | --- | --- |
| `search` | Hasta 160 caracteres del nombre o SKU. Ignora mayúsculas y minúsculas. | Vacío |
| `availability` | `all`, `available` (una o más unidades), `low` (de 1 a 3), `outOfStock` (cero) | `all` |
| `sortBy` | `name`, `sku`, `physicalStock`, `reservedStock`, `availableStock` | `name` |
| `direction` | `asc`, `desc` | `asc` |
| `page` | Entero positivo | 1 |
| `pageSize` | Entre 1 y 100 | 10 |

El SKU resuelve empates al ordenar. Cada producto incluye su versión para detectar cambios concurrentes. `GET /api/products/{id}` devuelve un único producto o un error 404.

## Cómo interpretar las existencias

La demo carga 12 productos y 3 reservas solo cuando la tabla de productos está vacía. La cámara `CAM-001` conserva dos unidades físicas y cero disponibles porque ambas siguen reservadas. Aunque la reserva venció, las unidades solo vuelven a estar disponibles cuando un administrador la cancela.

## Rendimiento

Para una página con resultados, PostgreSQL calcula los totales filtrados en una consulta y devuelve la página ordenada en otra. Si la página está vacía, basta la primera. Desde `backend` se puede verificar el conteo con `dotnet test StockAlerta.slnx --filter FullyQualifiedName~ProductQueryTests`.
