import { useEffect, useState, FormEvent } from 'react'
import { Link, Navigate, useParams } from 'react-router-dom'
import { HubConnectionBuilder } from '@microsoft/signalr'
import { api } from './api'
import { useDishes } from './dishes'
import { Photo, Reveal } from './ui'
type Review = { id: number; name: string; rating: number; comment: string }
const stars = (n: number) => '★'.repeat(n) + '☆'.repeat(5 - n)

export function DishPage() {
  const { slug } = useParams()
  const { dishes, status } = useDishes()
  const dish = dishes.find(d => d.slug === slug)
  const [list, setList] = useState<Review[]>([]), [rating, setRating] = useState(5), [msg, setMsg] = useState('')
  const load = () => api<Review[]>(`/dishes/${slug}/reviews`).then(setList).catch(() => setMsg('Yorumlar yüklenemedi.'))
  useEffect(() => {
    load()
    // SignalR: başka biri yorum yapınca liste anında yenilenir
    const hub = new HubConnectionBuilder().withUrl(import.meta.env.VITE_API_URL + '/hubs/reviews', { withCredentials: false }).withAutomaticReconnect().build()
    const join = () => hub.invoke('Join', slug).then(load)
    hub.on('changed', load); hub.onreconnected(join)
    const started = hub.start().then(join).catch(() => {})
    return () => { started.finally(() => hub.stop()) }
  }, [slug])
  if (status) return <section><p role="status">{status}</p></section>
  if (!dish) return <Navigate to="/menu" />
  const send = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault(); const form = e.currentTarget; setMsg('')
    try { await api(`/dishes/${slug}/reviews`, { rating, comment: new FormData(form).get('comment') }); form.reset(); await load() }
    catch (x: any) { setMsg(x.message) }
  }
  const avg = list.reduce((a, r) => a + r.rating, 0) / (list.length || 1)
  return <section>
    <Link to="/menu">Menüye dön</Link>
    <div className="row g-5 mt-0">
      <div className="col-lg-6"><Photo dish={dish} /></div>
      <div className="col-lg-6">
        <h2>{dish.name}</h2>
        <p className="stars">{list.length ? `${stars(Math.round(avg))} ${avg.toFixed(1)} (${list.length} yorum)` : 'Henüz puan yok'}</p>
        <p>{dish.info}</p><p><b>{dish.price} ₺</b>, hazırlık süresi yaklaşık {dish.minutes} dakika</p>
        <h3 className="h5">Malzemeler</h3>
        <div className="d-flex flex-wrap gap-2">{dish.ingredients.map(x => <span className="badge rounded-pill" key={x}>{x}</span>)}</div>
      </div>
    </div>
    <Reveal className="mt-5"><h3>Nasıl yapılır?</h3><ol>{dish.steps.map(s => <li key={s}>{s}</li>)}</ol></Reveal>
    <h3 className="mt-5">Yorumlar</h3>
    {localStorage.getItem('token')
      ? <form onSubmit={send}>
          <div>{[1, 2, 3, 4, 5].map(n => <button type="button" key={n} className="star" aria-label={n + ' puan'} aria-pressed={n === rating} onClick={() => setRating(n)}>{n <= rating ? '★' : '☆'}</button>)}</div>
          <textarea className="form-control mb-2" name="comment" aria-label="Yorumunuz" placeholder="Bu yemek nasıldı?" required minLength={2} maxLength={500} />
          <button className="btn">Yorumu gönder</button>
        </form>
      : <p>Puan vermek ve yorum yazmak için <Link to="/giris">giriş yapın</Link>.</p>}
    <p role="alert">{msg}</p>
    {list.map(r => <div className="review page" key={r.id}><b>{r.name}</b> <span className="stars">{stars(r.rating)}</span><p>{r.comment}</p></div>)}
  </section>
}
