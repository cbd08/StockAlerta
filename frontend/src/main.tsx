import { createRoot } from 'react-dom/client'
import { Component, lazy, Suspense, useCallback, useEffect, useState, type ReactNode } from 'react'
import { BrowserRouter, Link, Navigate, NavLink, Route, Routes, useLocation } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { Toaster, toast } from 'sonner'
import * as Popover from '@radix-ui/react-popover'
import * as Dropdown from '@radix-ui/react-dropdown-menu'
import { Bell, Boxes, ChevronRight, CircleHelp, ClipboardList, LayoutDashboard, LogOut, Menu, Plus, RefreshCw, X } from 'lucide-react'
import { readSession, sessionKey, useApi, type User, type Page, type Reservation, type Product } from './api'
import { Brand, Button, Modal } from './components/ui'
import { Login } from './Login'
import { Dashboard } from './Dashboard'
import { Inventory, Reservations } from './Lists'

import '@fontsource-variable/dm-sans'
import './style.css'

const NewReservation = lazy(() => import('./Reservations').then(m => ({ default: m.NewReservation })))
const ReservationDetails = lazy(() => import('./Reservations').then(m => ({ default: m.ReservationDetails })))
const client = new QueryClient()
const links = [
  { path: '/', label: 'Resumen', icon: LayoutDashboard },
  { path: '/inventario', label: 'Inventario', icon: Boxes },
  { path: '/reservas', label: 'Reservas', icon: ClipboardList },
]

export type Actions = {
  reserve: (product?: Product) => void
  inspect: (item: Reservation) => void
}

function Navigation({ onClick }: { onClick?: () => void }) {
  return <nav>{links.map(({ path, label, icon: Icon }) =>
    <NavLink key={path} to={path} end onClick={onClick}><Icon />{label}</NavLink>)}</nav>
}

function Alerts() {
  const { data, isError } = useApi<Page<Reservation>>('reservations?status=expired&pageSize=1')
  return <Popover.Root>
    <Popover.Trigger className="icon-btn bell" aria-label="Notificaciones">
      <Bell />{data && data.totalCount > 0 && <i />}
    </Popover.Trigger>
    <Popover.Portal>
      <Popover.Content className="popup" align="end" sideOffset={12}>
        <h3>Notificaciones</h3>
        {!data ? <p>{isError ? 'No se pudieron consultar las alertas.' : 'Cargando…'}</p> :
        data.totalCount === 0 ? <p>No hay reservas vencidas.</p> :
        <Popover.Close asChild><Link to="/reservas?status=expired">
          <strong>Reservas vencidas ({data.totalCount})</strong>
          <p>Aún retienen unidades. Revisar reservas →</p>
        </Link></Popover.Close>}
      </Popover.Content>
    </Popover.Portal>
  </Popover.Root>
}

function Workspace({ user, logout }: { user: User; logout: () => void }) {
  const { pathname } = useLocation()
  const title = links.find(l => l.path === pathname)?.label ?? 'Resumen'
  const [menu, setMenu] = useState(false)
  const [help, setHelp] = useState(false)
  const [booking, setBooking] = useState<{ product?: Product }>()
  const [detail, setDetail] = useState<Reservation>()
  const [refreshing, setRefreshing] = useState(false)
  const actions: Actions = { reserve: product => setBooking({ product }), inspect: setDetail }
  useEffect(() => {
    document.title = title + ' · StockAlerta'
    window.scrollTo(0, 0)
    setMenu(false)
  }, [title])
  async function refresh() {
    setRefreshing(true)
    await client.invalidateQueries()
    setRefreshing(false)
  }

  return <div className="workspace">
    <aside className="sidebar">
      <Link to="/" aria-label="StockAlerta"><Brand /></Link>
      <div className="nav-label">Menú principal</div>
      <Navigation />
      <div className="sidebar-end">
        <button className="help" onClick={() => setHelp(true)}><CircleHelp />Guía rápida</button>
        <div className="profile">
          <span className="avatar">{user.email[0].toUpperCase()}</span>
          <div className="min-w-0"><b>{user.role}</b><small title={user.email}>{user.email}</small></div>
          <button className="icon-btn" aria-label="Cerrar sesión" title="Cerrar sesión" onClick={logout}><LogOut /></button>
        </div>
      </div>
    </aside>
    <header className="topbar">
      <div className="breadcrumb">Espacio de trabajo <ChevronRight size={15} /> <b>{title}</b></div>
      <div className="mobile-brand">
        <Dropdown.Root open={menu} onOpenChange={setMenu}>
          <Dropdown.Trigger className="icon-btn" aria-label="Menú">{menu ? <X /> : <Menu />}</Dropdown.Trigger>
          <Dropdown.Portal><Dropdown.Content align="start" className="popup mobile-menu" sideOffset={10}>
            <b>{user.role}</b><p>{user.email}</p>
            {links.map(({ path, label, icon: Icon }) => <Dropdown.Item key={path} asChild>
              <Link to={path}><Icon />{label}</Link></Dropdown.Item>)}
            <Dropdown.Item onSelect={() => setHelp(true)}><CircleHelp />Guía rápida</Dropdown.Item>
            <Dropdown.Item onSelect={logout}><LogOut />Cerrar sesión</Dropdown.Item>
          </Dropdown.Content></Dropdown.Portal>
        </Dropdown.Root>
        <Brand />
      </div>
      <div className="flex items-center gap-2">
        <span className="date">{new Intl.DateTimeFormat('es-PE', { dateStyle: 'full' }).format(new Date())}</span>
        <button className="icon-btn" aria-label="Actualizar" title="Actualizar" disabled={refreshing} onClick={refresh}>
          <RefreshCw className={refreshing ? 'animate-spin' : ''} />
        </button>
        <Alerts />
      </div>
    </header>
    <main>
      <div className="heading">
        <div><h1>{title}</h1><p className="hint">{pathname === '/inventario' ? 'Consulta las unidades físicas, reservadas y disponibles.' :
          pathname === '/reservas' ? 'Revisa los pedidos y gestiona sus vencimientos.' : 'Estado del inventario y las reservas de tu tienda.'}</p></div>
        <Button onClick={() => actions.reserve()}><Plus /> Nueva reserva</Button>
      </div>
      <Routes>
        <Route path="/" element={<Dashboard {...actions} />} />
        <Route path="/inventario" element={<Inventory reserve={actions.reserve} />} />
        <Route path="/reservas" element={<Reservations inspect={actions.inspect} />} />
        <Route path="*" element={<Navigate replace to="/" />} />
      </Routes>
    </main>
    <Suspense fallback={null}>
      {booking && <NewReservation initial={booking.product} close={() => setBooking(undefined)} />}
      {detail && <ReservationDetails id={detail.id} user={user} close={() => setDetail(undefined)} />}
    </Suspense>
    {help && <Modal title="Guía rápida" description="Cómo gestionar una venta con StockAlerta." close={() => setHelp(false)}>
      <div className="guide">
        <h3>1. Aparta las unidades</h3><p>En Inventario, busca un producto y elige Reservar. Completa el cliente, el canal y el vencimiento.</p>
        <h3>2. Confirma el pago</h3><p>Abre la reserva pendiente y pulsa Confirmar venta. El stock físico disminuirá una sola vez.</p>
        <h3>3. Revisa las vencidas</h3><p>Una reserva vencida mantiene las unidades apartadas. Solo un administrador puede cancelarla y liberarlas.</p>
      </div>
    </Modal>}
  </div>
}

function App() {
  const [session, setSession] = useState(readSession)
  const logout = useCallback(() => {
    sessionStorage.removeItem(sessionKey)
    client.clear()
    setSession(null)
    document.title = 'Iniciar sesión · StockAlerta'
  }, [])
  useEffect(() => {
    if (!session) return
    const expire = () => { logout(); toast.info('Tu sesión venció. Ingresa de nuevo.') }
    const timer = setTimeout(expire, Math.max(0, Date.parse(session.expiresAt) - Date.now()))
    window.addEventListener('session-expired', expire)
    return () => { clearTimeout(timer); window.removeEventListener('session-expired', expire) }
  }, [logout, session])
  if (session) return <Workspace user={session.user} logout={logout} />
  return <Login success={data => {
    sessionStorage.setItem(sessionKey, JSON.stringify(data))
    setSession(data)
  }} />
}

class Boundary extends Component<{ children: ReactNode }> {
  state = { failed: false }
  static getDerivedStateFromError() { return { failed: true } }
  render() {
    return this.state.failed ? <div className="centered">No se pudo mostrar la pantalla.
      <Button onClick={() => window.location.reload()}>Recargar</Button></div> : this.props.children
  }
}

createRoot(document.getElementById('root')!).render(
  <Boundary><QueryClientProvider client={client}><BrowserRouter><App />
    <Toaster position="top-center" richColors closeButton />
  </BrowserRouter></QueryClientProvider></Boundary>,
)
