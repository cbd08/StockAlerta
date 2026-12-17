# Interfaz de StockAlerta

El frontend usa React, TypeScript y Vite. Los componentes de interfaz se construyeron con Tailwind CSS, primitivas de Radix y el patrón de composición de shadcn/ui. TanStack Query mantiene los datos de la API al día. Las vistas se actualizan al crear, confirmar o cancelar y vuelven a consultar el servidor cada 30 segundos mientras la pestaña está activa.

## Ejecutar en desarrollo

1. Inicia la [API con la base de demostración](autenticacion.md) en el puerto 5071.
2. En otra terminal de PowerShell, desde la carpeta `frontend`, ejecuta lo siguiente con Node.js 22.20 y npm.

```powershell
npm ci
$env:VITE_DEMO = "true"
npm run dev -- --host 127.0.0.1 --port 5173 --strictPort
```

3. Abre [StockAlerta](http://127.0.0.1:5173/). Elige **Vendedor** o **Administrador** para rellenar las credenciales de ejemplo y pulsa **Iniciar sesión**. Los botones de ejemplo solo aparecen si se activa `VITE_DEMO`. El servidor verifica las credenciales y aplica los permisos.
4. Para detener la interfaz, pulsa Ctrl+C en su terminal. Sigue la guía de autenticación para detener la base temporal.

Las peticiones usan la ruta relativa `/api`. Durante el desarrollo Vite la redirige a `http://127.0.0.1:5071`. La variable `API_TARGET` permite cambiar ese destino. En un despliegue estático, el servidor web debe redirigir `/api` al backend y servir `index.html` al recargar las rutas de la aplicación.

## Pruebas de interfaz

Ejecuta `npm run build` para comprobar los tipos y generar la carpeta `dist`. Para las pruebas de navegador usa una base de demostración recién creada. Los escenarios crean reservas y modifican el inventario.

Con la API y la interfaz ya activas, desde otra terminal en `frontend` con Google Chrome instalado, ejecuta:

```powershell
$env:PW_CHANNEL = "chrome"
npm run test:e2e
```

También puedes instalar Chromium con `npx playwright install chromium` y ejecutar las pruebas sin definir `PW_CHANNEL`. La dirección de prueba predeterminada es `http://127.0.0.1:5173` y puede cambiarse con `E2E_URL`.

| Escenario | Verificación |
| --- | --- |
| Inventario | Paginación, búsqueda, stock bajo, recarga de la sesión y cierre de sesión |
| Vendedor | Crear y confirmar una reserva sin mostrar la opción de cancelación |
| Administrador en móvil | Crear, cancelar y encontrar la reserva en la lista de canceladas |
| Dos sesiones | Conservar los datos del cliente y actualizar el stock antes de reintentar un conflicto de versión |
