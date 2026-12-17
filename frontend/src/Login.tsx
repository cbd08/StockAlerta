import { useState, type FormEvent } from 'react'
import { ArrowRight, Eye, EyeOff, LockKeyhole, Mail, UserRound, ShieldCheck } from 'lucide-react'
import { ApiError, request, type Session } from './api'
import { Brand, Button, Field, Failure } from './components/ui'

export function Login({ success }: { success: (session: Session) => void }) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [show, setShow] = useState(false)
  const [error, setError] = useState<ApiError>()
  const [pending, setPending] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (pending) return
    setError(undefined)
    setPending(true)
    try {
      success(await request<Session>('auth/login', { email: email.trim(), password }))
    } catch (e) { setError(e as ApiError) }
    finally { setPending(false) }
  }

  function fill(admin: boolean) {
    setEmail(admin ? 'admin@stockalerta.test' : 'vendedor@stockalerta.test')
    setPassword(admin ? 'AdminDemo!2026' : 'VentaDemo!2026')
    setError(undefined)
    setShow(false)
  }

  return <div className="login">
    <section className="signin">
      <Brand />
      <form onSubmit={submit}>
        <h1>Iniciar sesión</h1>
        <p className="hint">Ingresa tus datos para acceder a tu tienda.</p>
        <Field label="Correo electrónico" error={error?.fields?.email?.[0]}>
          <div className="input-wrap"><Mail /><input id="field-correo" type="email" aria-label="Correo electrónico" autoComplete="username"
            placeholder="nombre@empresa.com" required value={email} onChange={e => setEmail(e.target.value)} /></div>
        </Field>
        <Field label="Contraseña" error={error?.fields?.password?.[0]}>
          <div className="input-wrap"><LockKeyhole /><input id="field-contraseña" type={show ? 'text' : 'password'} aria-label="Contraseña"
            placeholder="Ingresa tu contraseña" autoComplete="current-password" required value={password}
            onChange={e => setPassword(e.target.value)} />
            <button type="button" className="icon-btn" aria-label={show ? 'Ocultar contraseña' : 'Mostrar contraseña'}
              onClick={() => setShow(!show)}>{show ? <EyeOff /> : <Eye />}</button>
          </div>
        </Field>
        {error && <Failure message={error.message} />}
        <Button className="w-full" disabled={pending}>{pending ? 'Ingresando…' : 'Iniciar sesión'}<ArrowRight /></Button>
        {import.meta.env.VITE_DEMO === 'true' && <div className="demo">
          <p>Probar con una cuenta de demo</p>
          <div className="grid grid-cols-2 gap-3">
            <Button type="button" variant="outline" disabled={pending} onClick={() => fill(true)}><ShieldCheck />Administrador</Button>
            <Button type="button" variant="outline" disabled={pending} onClick={() => fill(false)}><UserRound />Vendedor</Button>
          </div>
        </div>}
      </form>
    </section>
    <aside className="art">
      <img src="/inventario.svg" alt="" />
      <div><h2>Cada unidad en su lugar.</h2>
        <p>Gestiona el inventario y las reservas de tu tienda,<br /> tu web y WhatsApp.</p></div>
    </aside>
  </div>
}
