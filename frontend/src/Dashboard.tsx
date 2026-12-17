import { Link } from 'react-router-dom'
import { ArrowRight, Package, Boxes, Clock3, AlarmClock, ChevronRight, AlertTriangle } from 'lucide-react'
import { shortDate, statusLabel, useApi, type Products, type Page, type Reservation } from './api'
import { Badge, Empty, Failure, Loading } from './components/ui'
import { ProductTable } from './Lists'
import type { Actions } from './main'

export function Dashboard({ reserve, inspect }: Actions) {
  const inventory = useApi<Products>('products?sortBy=availableStock&direction=asc&pageSize=5')
  const latest = useApi<Page<Reservation>>('reservations?pageSize=5')
  const pending = useApi<Page<Reservation>>('reservations?status=pending&pageSize=1')
  const expired = useApi<Page<Reservation>>('reservations?status=expired&pageSize=1')
  const failure = [inventory, latest, pending, expired].find(q => q.isError)
  if (failure) return <Failure message={failure.error!.message} retry={() => failure.refetch()} />
  if (!inventory.data || !latest.data || !pending.data || !expired.data) return <Loading />
  const { summary, totalCount, items } = inventory.data
  const cards = [
    { label: 'Productos', value: totalCount, icon: Package, color: 'violet', path: '/inventario' },
    { label: 'Unidades disponibles', value: summary.availableStock, icon: Boxes, color: 'green', path: '/inventario?availability=available' },
    { label: 'Reservas pendientes', value: pending.data.totalCount, icon: Clock3, color: 'orange', path: '/reservas?status=pending' },
    { label: 'Reservas vencidas', value: expired.data.totalCount, icon: AlarmClock, color: 'red', path: '/reservas?status=expired' },
  ]
  const normal = totalCount - summary.lowStockProducts - summary.outOfStockProducts
  const first = normal / (totalCount || 1) * 100
  const second = (normal + summary.lowStockProducts) / (totalCount || 1) * 100
  const legend = [
    ['Stock normal', normal, 'var(--purple)'], ['Stock bajo', summary.lowStockProducts, '#f3ac38'],
    ['Agotados', summary.outOfStockProducts, '#f06375'],
  ] as const
  const alerts = items.filter(p => p.availableStock <= 3)
  return <div className="dashboard">
    <div className="stats">{cards.map(({ label, value, color, icon: Icon, path }) =>
      <Link className="card metric" key={label} to={path}>
        <span className={'tile ' + color}><Icon /></span>
        <div><span>{label}</span><strong>{value.toLocaleString('es-PE')}</strong></div>
      </Link>)}</div>
    <div className="dash-mid">
      <section className="card recent">
        <div className="card-title"><h2>Reservas recientes</h2>
          <Link to="/reservas">Ver todas <ArrowRight /></Link></div>
        {latest.data.items.length ? latest.data.items.map(r =>
          <button className="recent-item" key={r.id} onClick={() => inspect(r)}>
            <span className="avatar">{r.customerName.substring(0, 1).toUpperCase()}</span>
            <span className="min-w-0"><b>{r.customerName}</b><small>{r.quantity} × {r.productName}</small></span>
            <span className="recent-time"><span>{r.channel}</span><small>{shortDate(r.createdAt)}</small></span>
            <Badge status={r.status}>{statusLabel[r.status]}</Badge><ChevronRight size={17} />
          </button>) : <Empty>Aún no hay reservas.</Empty>}
      </section>
      <section className="card distribution">
        <div className="card-title"><h2>Estado del inventario</h2></div>
        <div className="chart">
          <div className="donut" style={{ background: totalCount ? 'conic-gradient(var(--purple) 0 ' + first + '%, #f3ac38 ' + first + '% ' + second + '%, #f06375 ' + second + '% 100%)' : '#eef0f6' }}>
            <div><strong>{totalCount}</strong>Productos</div>
          </div>
          <div className="legend">{legend.map(([label, count, color]) => <div key={label}>
            <i style={{ background: color }}/><span>{label}</span><b>{count}</b></div>)}</div>
        </div>
      </section>
    </div>
    <section className="card attention">
      <div className="card-title"><h2><AlertTriangle size={19} color="#c58216" />Alertas de stock</h2>
        <Link to="/inventario?sortBy=availableStock">Ver inventario <ArrowRight /></Link></div>
      {alerts.length ? <ProductTable items={alerts} reserve={reserve} /> : <Empty>No hay alertas de stock.</Empty>}
    </section>
  </div>
}
