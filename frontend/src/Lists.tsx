import { useEffect, useState } from 'react'
import { useLocation, useSearchParams } from 'react-router-dom'
import { ChevronRight, Plus, SearchX, Package } from 'lucide-react'
import { channels, shortDate, statusLabel, stockLabel, useApi, type Page, type Product, type Products, type Reservation } from './api'
import { Badge, Button, Failure, Header, Loading, Pagination, SearchField, type Sort } from './components/ui'
import type { Actions } from './main'

function useFilters(defaultSort: string, defaultDirection: string) {
  const [params, setParams] = useSearchParams()
  const location = useLocation()
  const [term, setTerm] = useState(params.get('search') || '')
  const field = params.get('sortBy') || defaultSort
  const direction = params.get('direction') || defaultDirection
  function update(values: Record<string, string>, replace = false) {
    const next = new URLSearchParams(params)
    next.delete('page')
    for (const [k, v] of Object.entries(values)) {
      if (v && v !== 'all') next.set(k, v)
      else next.delete(k)
    }
    setParams(next, { replace })
  }
  useEffect(() => { setTerm(params.get('search') || '') }, [location.key])
  useEffect(() => {
    if (term === (params.get('search') || '')) return
    const timer = setTimeout(() => update({ search: term }, true), 300)
    return () => clearTimeout(timer)
  }, [term, params])
  const sort: Sort = { field, direction, change: f => update({ sortBy: f, direction: f === field && direction === 'asc' ? 'desc' : 'asc' }) }
  const reset = () => { setTerm(''); setParams({}) }
  return { params, term, setTerm, sort, update, reset, go: (page: number) => update({ page: String(page) }) }
}

function NoResults({ reset }: { reset: () => void }) {
  return <div className="centered"><SearchX /> Sin resultados <Button variant="outline" onClick={reset}>Quitar filtros</Button></div>
}

function MobileSort({ sort, fields }: { sort: Sort; fields: Record<string, string> }) {
  return <div className="mobile-sort">
    <select aria-label="Ordenar por" value={sort.field} onChange={e => sort.change(e.target.value)}>
      {Object.entries(fields).map(([key, name]) => <option value={key} key={key}>Ordenar por {name}</option>)}
    </select>
    <button className="icon-btn" aria-label="Invertir orden" onClick={() => sort.change(sort.field)}>{sort.direction === 'asc' ? '↑' : '↓'}</button>
  </div>
}

export function Inventory({ reserve }: Pick<Actions, 'reserve'>) {
  const { params, term, setTerm, sort, update, reset, go } = useFilters('name', 'asc')
  const { data, isPending, error, refetch } = useApi<Products>('products?' + params)
  return <>
    {data && <div className="mini-stats">
      <span>Productos <b>{data.totalCount}</b></span><span>Físico <b>{data.summary.physicalStock}</b></span>
      <span>Reservado <b>{data.summary.reservedStock}</b></span><span>Disponible <b>{data.summary.availableStock}</b></span>
    </div>}
    <section className="card">
      <div className="toolbar">
        <SearchField value={term} onChange={setTerm} placeholder="Buscar por producto o SKU" />
        <select aria-label="Disponibilidad" value={params.get('availability') || 'all'} onChange={e => update({ availability: e.target.value })}>
          <option value="all">Todo el inventario</option><option value="available">Con disponibilidad</option>
          <option value="low">Stock bajo</option><option value="outOfStock">Agotados</option>
        </select>
        <MobileSort sort={sort} fields={{ name: 'producto', sku: 'SKU', availableStock: 'disponible', physicalStock: 'físico', reservedStock: 'reservado' }} />
      </div>
      {isPending ? <Loading /> : error ? <Failure message={error.message} retry={() => refetch()} /> :
        data.items.length ? <ProductTable items={data.items} reserve={reserve} sort={sort} /> : <NoResults reset={reset} />}
      {data && <Pagination data={data} go={go} />}
    </section>
  </>
}

export function ProductTable({ items, sort, reserve }: Pick<Actions, 'reserve'> & { items: Product[]; sort?: Sort }) {
  return <div className="table-wrap"><table className="product-list">
    <thead><tr><Header sort={sort} field="name">Producto</Header><Header sort={sort} field="sku">SKU</Header>
      <Header sort={sort} field="physicalStock">Físico</Header><Header sort={sort} field="reservedStock">Reservado</Header>
      <Header sort={sort} field="availableStock">Disponible</Header><th>Estado</th><th><span className="sr-only">Acción</span></th>
    </tr></thead>
    <tbody>{items.map(p => <tr key={p.id}>
      <td><div className="product-name"><span><Package size={18}/></span><b>{p.name}</b></div></td>
      <td>{p.sku}</td><td data-label="Físico">{p.physicalStock}</td><td data-label="Reservado">{p.reservedStock}</td>
      <td data-label="Disponible"><b>{p.availableStock}</b></td>
      <td><Badge status={p.stockStatus}>{stockLabel[p.stockStatus]}</Badge></td>
      <td>{p.availableStock > 0 ? <button onClick={() => reserve(p)} className="link-btn"><Plus size={15}/>Reservar</button> :
        <span className="muted" aria-label="Sin disponibilidad">—</span>}</td>
    </tr>)}</tbody>
  </table></div>
}

export function Reservations({ inspect }: Pick<Actions, 'inspect'>) {
  const { params, term, setTerm, sort, update, reset, go } = useFilters('createdAt', 'desc')
  const { data, isPending, error, refetch } = useApi<Page<Reservation>>('reservations?' + params)
  const status = params.get('status') || 'all'
  return <section className="card">
    <div className="tabs">{Object.entries({ all: 'Todas', pending: 'Pendientes', expired: 'Vencidas', confirmed: 'Confirmadas', cancelled: 'Canceladas' }).map(([key, name]) =>
      <button key={key} aria-pressed={status === key} onClick={() => update({ status: key })}>{name}</button>)}</div>
    <div className="toolbar">
      <SearchField value={term} onChange={setTerm} placeholder="Buscar por cliente, producto o SKU" />
      <select aria-label="Canal de venta" value={params.get('channel') || 'all'} onChange={e => update({ channel: e.target.value })}>
        <option value="all">Todos los canales</option>{channels.map(c => <option key={c}>{c}</option>)}
      </select>
      <MobileSort sort={sort} fields={{ createdAt: 'creación', expiresAt: 'vencimiento', productName: 'producto', customerName: 'cliente', channel: 'canal', quantity: 'cantidad' }} />
    </div>
    {isPending ? <Loading /> : error ? <Failure message={error.message} retry={() => refetch()} /> : !data.items.length ? <NoResults reset={reset} /> :
    <div className="table-wrap"><table className="reservation-list">
      <thead><tr><Header sort={sort} field="customerName">Cliente</Header><Header sort={sort} field="productName">Producto</Header>
        <Header sort={sort} field="quantity">Cant.</Header><Header sort={sort} field="channel">Canal</Header>
        <Header sort={sort} field="createdAt">Creación</Header><Header sort={sort} field="expiresAt">Vence</Header>
        <th>Estado</th><th><span className="sr-only">Detalle</span></th></tr></thead>
      <tbody>{data.items.map(r => <tr key={r.id} onClick={() => inspect(r)}>
        <td><b>{r.customerName}</b></td><td>{r.productName}<small>{r.sku}</small></td>
        <td data-label="Cantidad">{r.quantity}</td><td>{r.channel}</td>
        <td data-label="Creada">{shortDate(r.createdAt)}</td><td data-label="Vence">{shortDate(r.expiresAt)}</td>
        <td><Badge status={r.status}>{statusLabel[r.status]}</Badge></td>
        <td><button aria-label={'Ver reserva de ' + r.customerName} className="icon-btn"><ChevronRight /></button></td>
      </tr>)}</tbody>
    </table></div>}
    {data && <Pagination data={data} go={go} />}
  </section>
}
