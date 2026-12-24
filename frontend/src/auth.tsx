import { useEffect, useRef, useState, FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api } from './api'
declare const google: any, AppleID: any
type Props = { signIn: (d: { name: string; token: string }) => void }

// Form gönderimi: verileri okur, hatayı gösterir, çift tıklamayı engeller
function Form({ title, button, onSend, children }: { title: string; button: string; onSend: (d: any) => Promise<unknown>; children: React.ReactNode }) {
  const [msg, setMsg] = useState(''), [busy, setBusy] = useState(false)
  const submit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault(); setMsg(''); setBusy(true)
    try { await onSend(Object.fromEntries(new FormData(e.currentTarget))) } catch (x: any) { setMsg(x.message) }
    setBusy(false)
  }
  return <form onSubmit={submit}><h2>{title}</h2>{children}<p role="alert">{msg}</p><button className="btn" disabled={busy}>{button}</button></form>
}
const Field = ({ label, ...p }: { label: string } & React.InputHTMLAttributes<HTMLInputElement>) =>
  <label>{label}<input required {...p} /></label>

function Social({ signIn }: Props) {
  const ref = useRef<HTMLDivElement>(null), go = useNavigate(), [msg, setMsg] = useState('')
  const send = async (path: string, body: unknown) => {
    try { signIn(await api('/auth/' + path, body)); go('/rezervasyon') } catch (x: any) { setMsg(x.message) }
  }
  useEffect(() => {
    const client_id = import.meta.env.VITE_GOOGLE_CLIENT_ID
    if (!client_id || !(window as any).google) return
    google.accounts.id.initialize({ client_id, callback: (r: any) => send('google', { idToken: r.credential }) })
    google.accounts.id.renderButton(ref.current, { width: 280 })
  }, [])
  const apple = async () => {
    try {
      AppleID.auth.init({ clientId: import.meta.env.VITE_APPLE_CLIENT_ID, scope: 'name email', redirectURI: location.origin + '/giris', usePopup: true })
      const r = await AppleID.auth.signIn()
      const n = r.user?.name
      await send('apple', { idToken: r.authorization.id_token, name: n ? `${n.firstName} ${n.lastName}` : null })
    } catch { setMsg('Apple girişi tamamlanamadı.') }
  }
  return <div className="social"><div ref={ref} /><button className="apple" onClick={apple}>Apple ile giriş yap</button><p role="alert">{msg}</p></div>
}

export function Login({ signIn }: Props) {
  const go = useNavigate()
  return <div className="card">
    <Form title="Giriş yap" button="Giriş yap" onSend={async d => { signIn(await api('/auth/login', d)); go('/rezervasyon') }}>
      <Field label="E-posta" name="email" type="email" />
      <Field label="Şifre" name="password" type="password" />
      <Link to="/sifremi-unuttum">Şifremi unuttum</Link>
    </Form>
    <Social signIn={signIn} />
  </div>
}
export function Register({ signIn }: Props) {
  const go = useNavigate()
  return <div className="card">
    <Form title="Üye ol" button="Üye ol" onSend={async d => { signIn(await api('/auth/register', d)); go('/rezervasyon') }}>
      <Field label="Ad soyad" name="name" />
      <Field label="E-posta" name="email" type="email" />
      <Field label="Şifre (en az 8 karakter)" name="password" type="password" minLength={8} />
    </Form>
    <Social signIn={signIn} />
  </div>
}
export function Forgot({ signIn }: Props) {
  const [email, setEmail] = useState(''), go = useNavigate()
  return <div className="card">{!email
    ? <Form key="a" title="Şifremi unuttum" button="Kod gönder" onSend={async d => { await api('/auth/forgot', d); setEmail(d.email) }}>
        <Field label="E-posta" name="email" type="email" />
      </Form>
    : <Form key="b" title="Yeni şifre belirle" button="Şifreyi kaydet" onSend={async d => { signIn(await api('/auth/reset', { ...d, email })); go('/rezervasyon') }}>
        <p>{email} kayıtlıysa 6 haneli kod gönderildi.</p>
        <Field label="Kod" name="code" inputMode="numeric" maxLength={6} />
        <Field label="Yeni şifre" name="password" type="password" minLength={8} />
      </Form>}
  </div>
}
export function Reservations() {
  const [list, setList] = useState<{ id: number; date: string; time: string; guests: number }[]>([])
  const load = () => api('/reservations').then(setList).catch(() => {})
  useEffect(() => { load() }, [])
  return <div className="card">
    <Form title="Rezervasyon" button="Rezervasyon yap" onSend={async d => { await api('/reservations', { ...d, guests: +d.guests }); await load() }}>
      <Field label="Tarih" name="date" type="date" min={new Date().toLocaleDateString('sv')} />
      <Field label="Saat (12:00-22:00)" name="time" type="time" min="12:00" max="22:00" />
      <Field label="Kişi sayısı" name="guests" type="number" min={1} max={12} defaultValue={2} />
    </Form>
    <h3>Rezervasyonlarım</h3>
    {!list.length && <p>Henüz rezervasyonunuz yok. Yukarıdan tarih ve saat seçin.</p>}
    {list.map(r => <p className="res-row" key={r.id}>{r.date} {r.time.slice(0, 5)}, {r.guests} kişi
      <button className="link" onClick={() => api('/reservations/' + r.id, undefined, 'DELETE').then(load)}>İptal et</button></p>)}
  </div>
}
