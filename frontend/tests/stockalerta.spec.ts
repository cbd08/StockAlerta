import { test, expect, type Page } from '@playwright/test'

async function login(page: Page, role: 'Vendedor' | 'Administrador') {
  await page.goto('/')
  await page.getByRole('button', { name: role, exact: true }).click()
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByText('Reservas recientes')).toBeVisible()
}

async function prepare(page: Page, customer: string) {
  await page.getByRole('button', { name: 'Nueva reserva' }).click()
  const modal = page.getByRole('dialog')
  await modal.getByRole('searchbox').fill('CAB-001')
  await modal.getByRole('button', { name: /Cable USB-C/ }).click()
  await modal.getByRole('textbox', { name: 'Cliente', exact: true }).fill(customer)
  await modal.getByRole('spinbutton', { name: 'Cantidad', exact: true }).fill('2')
}

async function save(page: Page) {
  await page.getByRole('button', { name: 'Crear reserva' }).click()
  await expect(page.getByRole('dialog')).toBeHidden()
  await expect(page.getByText(/Reserva creada para/)).toBeVisible()
}

test('inventario, filtros, página y sesión', async ({ page }) => {
  await login(page, 'Vendedor')
  await page.getByRole('link', { name: 'Inventario', exact: true }).click()
  await page.getByRole('button', { name: 'Página siguiente' }).click()
  await expect(page.getByText('11–12 de 12')).toBeVisible()
  await page.getByRole('searchbox').fill('teclado')
  await expect(page.getByText('1–2 de 2')).toBeVisible()
  await page.getByLabel('Disponibilidad').selectOption('low')
  await expect(page.getByText('1–1 de 1')).toBeVisible()
  await page.reload()
  await expect(page.getByText('TEC-001')).toBeVisible()
  await page.getByRole('button', { name: 'Cerrar sesión' }).click()
  await expect(page.getByRole('heading', { name: 'Iniciar sesión' })).toBeVisible()
})

test('el vendedor confirma una venta, sin permiso para cancelar', async ({ page }) => {
  await login(page, 'Vendedor')
  const name = 'Venta ' + Date.now()
  await prepare(page, name)
  await save(page)
  await page.getByRole('link', { name: 'Reservas', exact: true }).click()
  await page.getByText(name, { exact: true }).click()
  const modal = page.getByRole('dialog')
  await expect(modal.getByText('Cancelar reserva')).toHaveCount(0)
  await modal.getByText('Confirmar venta').click()
  await modal.getByText('Sí, confirmar').click()
  await expect(page.getByRole('row').filter({ hasText: name })).toContainText('Confirmada')
})

test('administrador en móvil crea y cancela', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 720 })
  await login(page, 'Administrador')
  const name = 'Móvil ' + Date.now()
  await prepare(page, name)
  await save(page)
  await page.getByRole('button', { name: 'Menú', exact: true }).click()
  await page.getByRole('menuitem', { name: 'Reservas' }).click()
  await page.getByText(name, { exact: true }).click()
  const modal = page.getByRole('dialog')
  await modal.getByText('Cancelar reserva').click()
  await modal.getByText('Sí, cancelar').click()
  await expect(page.locator('tbody tr').filter({ hasText: name })).toContainText('Cancelada')
  await page.getByRole('button', { name: 'Canceladas', exact: true }).click()
  await expect(page.getByText(name, { exact: true })).toBeVisible()
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
})

test('una reserva concurrente exige actualizar y conserva los datos', async ({ page, context }) => {
  const second = await context.newPage()
  await login(page, 'Vendedor')
  await login(second, 'Administrador')
  const name = 'Segundo ' + Date.now()
  await prepare(page, 'Primero ' + Date.now())
  await prepare(second, name)
  await save(page)
  await second.getByText('Crear reserva', { exact: true }).click()
  await expect(second.getByRole('alert')).toContainText('inventario cambió')
  await second.getByText('Actualizar stock').click()
  await expect(second.getByRole('textbox', { name: 'Cliente', exact: true })).toHaveValue(name)
  await expect(second.getByRole('button', { name: 'Crear reserva' })).toBeEnabled()
  await save(second)
})
