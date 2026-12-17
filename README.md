# StockAlerta

StockAlerta permite a una tienda apartar productos mientras espera el pago de pedidos recibidos por distintos canales. El inventario distingue las unidades físicas, las reservadas y las que todavía se pueden vender.

## Ejecutar la demo con Docker Compose

Con Docker Desktop en modo de contenedores Linux o Docker Engine con Compose, abre una terminal en la raíz del repositorio y ejecuta:

```sh
docker compose up --build
```

Cuando los tres servicios estén listos, abre [StockAlerta en tu equipo](http://127.0.0.1:8080). La primera ejecución requiere Internet para descargar imágenes y dependencias. Puedes usar la demo sin instalar Node.js, .NET ni PostgreSQL en el equipo.

| Rol | Correo | Contraseña de demostración |
| --- | --- | --- |
| Vendedor | vendedor@stockalerta.test | VentaDemo!2026 |
| Administrador | admin@stockalerta.test | AdminDemo!2026 |

En la pantalla de acceso, pulsa el botón del rol para rellenar las credenciales y luego **Iniciar sesión**. Prueba a reservar dos unidades del cable USB-C. Al confirmar la venta se descuentan del stock físico. Si cancelas la reserva como administrador, las unidades vuelven a estar disponibles.

### Qué inicia el comando

1. **db** ejecuta PostgreSQL 16 y conserva sus datos en el volumen `pgdata`.
2. **api** espera a que PostgreSQL acepte conexiones, aplica las migraciones de EF Core 10 y prepara la demo. Una base nueva comienza con dos usuarios, doce productos y tres reservas.
3. **web** espera a que la API responda y sirve React con Nginx. Solo publica el puerto local 8080. Nginx dirige las solicitudes de `/api/` al backend y permite recargar directamente las rutas del frontend.

### Comprobar, detener y volver a iniciar

- Para ejecutar en segundo plano usa `docker compose up --build -d --wait`.
- Comprueba el estado con `docker compose ps` o abre [la ruta de salud](http://127.0.0.1:8080/health). Si un servicio no arranca, consulta `docker compose logs --tail=80`.
- Detén la demo con Ctrl+C si está en primer plano. Usa `docker compose down` para retirar los contenedores y conservar el volumen. Al volver a ejecutar el comando inicial, se mantienen las reservas. Si reinicias la API, vuelve a iniciar sesión.
- Si el puerto está ocupado, crea un archivo `.env` junto a `docker-compose.yml` con `STOCKALERTA_PORT=8090` y abre [el puerto alternativo](http://127.0.0.1:8090).

La configuración de Compose está pensada para una demostración local. Usa cuentas de ejemplo, HTTP y una clave JWT temporal. Para personalizar la contraseña interna de PostgreSQL, define `STOCKALERTA_DB_PASSWORD` en el archivo `.env` antes de crear el volumen por primera vez. Usa un valor alfanumérico y no publiques el archivo.

## Guías técnicas

[Modelo de datos](docs/modelo-datos.md) · [Autenticación](docs/autenticacion.md) · [Inventario](docs/inventario.md) · [Reservas](docs/reservas.md) · [Frontend y pruebas de navegador](docs/frontend.md)
