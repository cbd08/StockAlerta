import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: './tests',
  workers: 1,
  use: {
    baseURL: process.env.E2E_URL || 'http://127.0.0.1:5173',
    channel: process.env.PW_CHANNEL,
    locale: 'es-PE',
    timezoneId: 'America/Lima',
    viewport: { width: 1366, height: 820 },
    screenshot: 'only-on-failure',
  },
})
