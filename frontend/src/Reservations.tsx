import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Check, Clock3, Package, RefreshCw, X } from 'lucide-react'
import { toast } from 'sonner'
import { ApiError, channels, request, shortDate, statusLabel, useApi, type Booking, type Product, type Products, type Reservation, type User } from './api'
import { Badge, Button, Empty, Failure, Field, Loading, Modal, SearchField } from './components/ui'

function localTime(date: Date) {
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16)
}

function ChooseProduct({ select }: { select: (p: Product) => void }) {
  const [input, setInput] = useState('')
  const [term, setTerm] = useState('')
  useEffect(() => {
    const timer = setTimeout(() => setTerm(input.trim()), 250)
    return () => clearTimeout(timer)
  }, [input])
  const { data, error, isPending, refetch } = useApi<Products>(
    'products?availability=available&pageSize=100&search=' + encodeURIComponent(term))
  return <Field label="Producto">
    <SearchField id="field-producto" value={input} onChange={setInput} placeholder="Buscar producto o SKU" />
    <div className="picker">
      {isPending || input.trim() !== term ? <Loading /> : error ? <Failure message={error.message} retry={() => refetch()} /> :
        !data.items.length ? <Empty>Sin productos disponibles.</Empty> :
        data.items.map(p => <button type="button" key={p.id} onClick={() => select(p)}>
          <span><b>{p.name}</b><small>{p.sku}</small></span>
          <span>{p.availableStock} disp.</span>
        </button>)}
    </div>
    {data && data.totalPages > 1 && <p className="hint">Busca por nombre o SKU para ver más productos.</p>}
  </Field>
}

export function NewReservation({ initial, close }: { initial?: Product; close: () => void }) {
  const client = useQueryClient()
  const [product, setProduct] = useState(initial)
  const [name, setName] = useState('')
  const [channel, setChannel] = useState(channels[0])
  const [qty, setQty] = useState('1')
  const [expires, setExpires] = useState(() => localTime(new Date(Date.now() + 86400000)))
  const [problem, setProblem] = useState<ApiError>()
  const [stale, setStale] = useState(false)
  const [refreshing, setRefreshing] = useState(false)
  const save = useMutation<{ id: string }, ApiError, Booking>({
    mutationFn: input => request('reservations', input),
    onSuccess: () => {
      client.invalidateQueries()
      toast.success('Reserva creada para ' + name.trim())
      close()
    },
    onError: e => {
      setProblem(e)
      if (e.status === 409) {
        setStale(true)
        client.invalidateQueries()
      }
    },
  })
  const busy = save.isPending || refreshing
  function select(next?: Product) {
    setProduct(next)
    setStale(false)
    setProblem(undefined)
  }
  async function refresh() {
    if (!product) return
    setRefreshing(true)
    try {
      const next = await request<Product>('products/' + product.id)
      select(next)
      toast.info('Stock actualizado. Revisa la cantidad antes de guardar.')
    } catch (e) { setProblem(e as ApiError) }
    finally { setRefreshing(false) }
  }
  function submit(e: FormEvent) {
    e.preventDefault()
    if (!product || busy || stale) return
    if (!name.trim()) return setProblem(new ApiError('Ingresa el nombre del cliente.', 400))
    if (new Date(expires).getTime() <= Date.now())
      return setProblem(new ApiError('El vencimiento debe ser futuro.', 400))
    setProblem(undefined)
    save.mutate({ productId: product.id, productVersion: product.version, customerName: name.trim(),
      quantity: Number(qty), channel, expiresAt: new Date(expires).toISOString() })
  }
  return <Modal title="Nueva reserva" description="Aparta unidades hasta que el cliente confirme la compra." close={close} busy={busy} wide>
    <form className="new-form" onSubmit={submit}>
      <fieldset disabled={busy}>
        {product ? <div className="selected">
          <Package /><div><b>{product.name}</b><small>{product.sku} · {product.availableStock} disponibles</small></div>
          <button type="button" className="link-btn" onClick={() => select()}>Cambiar</button>
        </div> : <ChooseProduct select={select} />}
        <Field label="Cliente" error={problem?.fields.customername?.[0]}>
          <input id="field-cliente" aria-label="Cliente" required maxLength={120} placeholder="Nombre del cliente" value={name} onChange={e => setName(e.target.value)} />
        </Field>
        <div className="grid grid-cols-2 gap-4">
          <Field label="Cantidad" error={problem?.fields.quantity?.[0]}>
            <input id="field-cantidad" aria-label="Cantidad" type="number" required min={1} max={product?.availableStock} step={1} value={qty} onChange={e => setQty(e.target.value)} />
          </Field>
          <Field label="Canal de venta" error={problem?.fields.channel?.[0]}>
            <select id="field-canal" aria-label="Canal de venta" value={channel} onChange={e => setChannel(e.target.value)}>
              {channels.map(c => <option key={c}>{c}</option>)}
            </select>
          </Field>
        </div>
        <Field label="Vencimiento · hora local" error={problem?.fields.expiresat?.[0]}>
          <input id="field-vencimiento" aria-label="Vencimiento" type="datetime-local" required min={localTime(new Date())} value={expires} onChange={e => setExpires(e.target.value)} />
        </Field>
      </fieldset>
      {problem && <Failure message={problem.message} />}
      {product?.availableStock === 0 && <Failure message="Ya no hay unidades disponibles. Elige otro producto." />}
      <div className="actions">
        <Button type="button" variant="outline" onClick={close} disabled={busy}>Cancelar</Button>
        {stale ? <Button type="button" onClick={refresh} disabled={busy}><RefreshCw />Actualizar stock</Button> :
          <Button disabled={!product?.availableStock || busy}>{busy ? 'Guardando…' : 'Crear reserva'}</Button>}
      </div>
    </form>
  </Modal>
}

type Operation = 'confirm' | 'cancel'

export function ReservationDetails({ id, user, close }: { id: string; user: User; close: () => void }) {
  const client = useQueryClient()
  const path = 'reservations/' + id
  const { data, isPending, error, refetch } = useApi<Reservation>(path)
  const [operation, setOperation] = useState<Operation>()
  const action = useMutation<void, ApiError, Operation>({
    mutationFn: type => request(path + '/' + type, {}),
    onSuccess: (_, type) => {
      client.invalidateQueries()
      toast.success(type === 'confirm' ? 'Venta confirmada. Inventario actualizado.' : 'Reserva cancelada. Unidades liberadas.')
      close()
    },
    onError: () => {
      setOperation(undefined)
      client.invalidateQueries()
    },
  })
  const expired = data?.status === 'expired'
  const open = data?.status === 'pending' || expired
  const canCancel = user.role === 'Administrador' && open
  const confirmSale = operation === 'confirm'
  return <Modal title="Detalle de reserva" description="Consulta las unidades apartadas y el estado del pedido." close={close} busy={action.isPending}>
    {isPending ? <Loading /> : error ? <Failure message={error.message} retry={() => refetch()} /> : <>
      <div className="selected">
        <div><b>{data.productName}</b><small>{data.sku}</small></div>
        <Badge status={data.status}>{statusLabel[data.status]}</Badge>
      </div>
      <dl className="details">
        <dt>Cliente</dt><dd>{data.customerName}</dd>
        <dt>Canal</dt><dd>{data.channel}</dd>
        <dt>Unidades</dt><dd>{data.quantity}</dd>
        <dt>Creación</dt><dd>{shortDate(data.createdAt)}</dd>
        <dt>Vencimiento</dt><dd>{shortDate(data.expiresAt)}</dd>
        {data.closedAt && <><dt>Cierre</dt><dd>{shortDate(data.closedAt)}</dd></>}
      </dl>
      {expired && <div className="warning"><Clock3 />La reserva venció. {canCancel ? 'Cancélala para liberar el stock.' : 'Pide a un administrador que libere el stock.'}</div>}
      {action.error && <Failure message={action.error.message} />}
      {operation && open && (!confirmSale || !expired) ? <>
        <p className="prompt">{confirmSale ? '¿Ya recibiste el pago? Se descontarán ' + data.quantity + ' unidades del stock físico.' :
          '¿Cancelar esta reserva? Se liberarán ' + data.quantity + ' unidades.'}</p>
        <div className="actions">
          <Button variant="outline" disabled={action.isPending} onClick={() => setOperation(undefined)}>Volver</Button>
          <Button variant={confirmSale ? 'default' : 'destructive'} disabled={action.isPending} onClick={() => action.mutate(operation)}>
            {action.isPending ? 'Guardando…' : confirmSale ? 'Sí, confirmar' : 'Sí, cancelar'}
          </Button>
        </div>
      </> : <div className="actions">
        {canCancel && <Button variant="outline" className="cancel" onClick={() => setOperation('cancel')}><X />Cancelar reserva</Button>}
        {data.status === 'pending' && <Button onClick={() => setOperation('confirm')}><Check />Confirmar venta</Button>}
        {!open && <Button variant="outline" onClick={close}>Cerrar detalle</Button>}
      </div>}
    </>}
  </Modal>
}
