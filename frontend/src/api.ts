import { useQuery } from '@tanstack/react-query'

export type User = { id: string; email: string; role: 'Administrador' | 'Vendedor' }
export type Session = { accessToken: string; expiresAt: string; user: User }
export type Product = {
  id: string; sku: string; name: string; version: number
  physicalStock: number; reservedStock: number; availableStock: number
  stockStatus: 'normal' | 'low' | 'outOfStock'
}
export type Reservation = {
  id: string; productId: string; sku: string; productName: string; customerName: string
  quantity: number; channel: string; createdAt: string; expiresAt: string; closedAt: string | null
  status: 'pending' | 'expired' | 'confirmed' | 'cancelled'
}
export type Page<T> = { items: T[]; page: number; pageSize: number; totalPages: number; totalCount: number }
export type Products = Page<Product> & {
  summary: { physicalStock: number; availableStock: number; reservedStock: number; lowStockProducts: number; outOfStockProducts: number }
}
export type Booking = {
  productId: string; productVersion: number; quantity: number; channel: string
  customerName: string; expiresAt: string
}

export const sessionKey = 'stockalerta.session'
export function readSession(): Session | null {
  try {
    const session = JSON.parse(sessionStorage.getItem(sessionKey) || 'null')
    if (session?.accessToken && session.user?.email && Date.parse(session.expiresAt) > Date.now()) return session
  } catch { sessionStorage.removeItem(sessionKey) }
  return null
}

export class ApiError extends Error {
  constructor(message: string, public status: number, public fields: Record<string, string[]> = {}) {
    super(message)
  }
}

export async function request<T>(path: string, body?: object, signal?: AbortSignal): Promise<T> {
  const login = path === 'auth/login'
  const token = !login && readSession()?.accessToken
  const headers = new Headers({ Accept: 'application/json, application/problem+json' })
  if (token) headers.set('Authorization', 'Bearer ' + token)
  if (body) headers.set('Content-Type', 'application/json')
  const response = await fetch('/api/' + path, {
    method: body ? 'POST' : 'GET', headers, signal, body: JSON.stringify(body), cache: 'no-store',
  }).catch(err => {
    if (signal?.aborted) throw err
    throw new ApiError('No hay conexión con el servidor. Revisa tu red y vuelve a intentar.', 0)
  })
  if (response.status === 204) return undefined as T
  const data = await response.json().catch(() => null)
  if (!response.ok) {
    if (!login && response.status === 401 && token === readSession()?.accessToken)
      window.dispatchEvent(new Event('session-expired'))
    const fields = Object.fromEntries(Object.entries<string[]>(data?.errors ?? {}).map(([key, value]) =>
      [key.replace(/^\$\./, '').toLowerCase(), value]))
    const fallback = response.status === 400 ? 'Revisa los campos indicados.' : 'No se pudo completar la operación.'
    throw new ApiError(response.status >= 500 ? 'El servidor no está disponible. Vuelve a intentar.' :
      response.status === 400 ? fallback : data?.title || fallback, response.status, fields)
  }
  if (!data) throw new ApiError('El servidor devolvió una respuesta inesperada.', 502)
  return data
}

export function useApi<T>(path: string, enabled = true) {
  return useQuery<T, ApiError>({
    queryKey: [path],
    queryFn: ({ signal }) => request<T>(path, undefined, signal),
    enabled, staleTime: 10000, refetchInterval: 30000, retry: false,
  })
}

export const shortDate = (value: string) => new Intl.DateTimeFormat('es-PE',
  { day: '2-digit', month: 'short', hour: '2-digit', minute: '2-digit', hour12: false }).format(new Date(value))

export const stockLabel = { normal: 'Disponible', low: 'Stock bajo', outOfStock: 'Agotado' }
export const statusLabel = { pending: 'Pendiente', expired: 'Vencida', confirmed: 'Confirmada', cancelled: 'Cancelada' }
export const channels = ['WhatsApp', 'Tienda', 'Instagram', 'Facebook', 'Web', 'Otro']
