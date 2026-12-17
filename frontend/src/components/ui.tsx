import { type ComponentProps, type ReactNode } from 'react'
import { Slot } from '@radix-ui/react-slot'
import * as Dialog from '@radix-ui/react-dialog'
import { cva, type VariantProps } from 'class-variance-authority'
import { clsx, type ClassValue } from 'clsx'
import { twMerge } from 'tailwind-merge'
import { AlertCircle, ArrowDown, ArrowUp, ArrowUpDown, ChevronLeft, ChevronRight, LoaderCircle, Search, SearchX, X } from 'lucide-react'
import type { Page } from '../api'

export function cn(...input: ClassValue[]) {
  return twMerge(clsx(input))
}

const button = cva('btn inline-flex items-center justify-center gap-2 font-semibold transition-colors', {
  variants: { variant: { default: 'primary', outline: 'outline-btn', ghost: 'ghost', destructive: 'danger' } },
  defaultVariants: { variant: 'default' },
})

export function Button({ className, variant, asChild, ...props }: ComponentProps<'button'> &
  VariantProps<typeof button> & { asChild?: boolean }) {
  const Comp = asChild ? Slot : 'button'
  return <Comp className={cn(button({ variant }), className)} {...props} />
}

export function Modal({ title, description, children, close, busy = false, wide = false }: {
  title: string; description: string; children: ReactNode; close: () => void; busy?: boolean; wide?: boolean
}) {
  return <Dialog.Root open onOpenChange={open => { if (!open && !busy) close() }}>
    <Dialog.Portal>
      <Dialog.Overlay className="overlay" />
      <Dialog.Content className={cn('modal', wide && 'wide')}>
        <div className="flex items-start justify-between gap-3">
          <Dialog.Title className="text-xl font-bold tracking-tight">{title}</Dialog.Title>
          <Dialog.Close className="icon-btn" aria-label="Cerrar" disabled={busy}><X /></Dialog.Close>
        </div>
        <Dialog.Description className="hint mb-5">{description}</Dialog.Description>
        {children}
      </Dialog.Content>
    </Dialog.Portal>
  </Dialog.Root>
}

export function Brand() {
  return <div className="brand"><img src="/marca.svg" alt="" width="33" height="35" />Stock<span>Alerta</span></div>
}

export function Field({ label, error, children }: { label: string; error?: string; children: ReactNode }) {
  const id = 'field-' + label.split(' ')[0].toLowerCase()
  return <div className={cn('field', error && 'invalid')}>
    <label className="label block" htmlFor={id}>{label}</label>{children}
    {error && <small role="alert">{error}</small>}
  </div>
}

export function SearchField({ id, value, onChange, placeholder }: {
  id?: string; value: string; onChange: (v: string) => void; placeholder: string
}) {
  return <div className="input-wrap search">
    <Search /><input id={id} type="search" aria-label={placeholder} placeholder={placeholder}
      maxLength={160} value={value} onChange={e => onChange(e.target.value)} />
  </div>
}

export function Failure({ message, retry }: { message: string; retry?: () => void }) {
  return <div className="failure" role="alert"><AlertCircle /><span>{message}</span>
    {retry && <button type="button" onClick={retry}>Reintentar</button>}
  </div>
}

export function Loading() {
  return <div className="centered" role="status"><LoaderCircle className="animate-spin" /> Cargando…</div>
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="centered"><SearchX />{children}</div>
}

export function Badge({ status, children }: { status: string; children: ReactNode }) {
  return <span className={'badge ' + status}>{children}</span>
}

export function Pagination({ data, go }: { data: Page<unknown>; go: (page: number) => void }) {
  const { page, totalPages, pageSize, totalCount } = data
  if (!totalCount) return null
  return <footer className="pagination">
    <span>{data.items.length ? (page - 1) * pageSize + 1 + '–' + Math.min(page * pageSize, totalCount) + ' de ' + totalCount : 'Sin resultados'}</span>
    <div className="flex items-center gap-3">
      <button className="icon-btn" aria-label="Página anterior" disabled={page <= 1} onClick={() => go(Math.min(page - 1, totalPages))}><ChevronLeft /></button>
      <span>{page} / {totalPages}</span>
      <button className="icon-btn" aria-label="Página siguiente" disabled={page >= totalPages} onClick={() => go(page + 1)}><ChevronRight /></button>
    </div>
  </footer>
}

export type Sort = { field: string; direction: string; change: (field: string) => void }
export function Header({ sort, field, children }: { sort?: Sort; field: string; children: ReactNode }) {
  if (!sort) return <th>{children}</th>
  const active = sort.field === field
  const up = sort.direction === 'asc'
  const Icon = active ? (up ? ArrowUp : ArrowDown) : ArrowUpDown
  return <th aria-sort={active ? up ? 'ascending' : 'descending' : 'none'}>
    <button className="inline-flex items-center gap-1" onClick={() => sort.change(field)}>{children}<Icon size={14} /></button>
  </th>
}
