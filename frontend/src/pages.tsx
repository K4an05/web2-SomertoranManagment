import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useDishes } from './dishes'
import { DishGrid, Reveal } from './ui'

export function Menu() {
  const { dishes, status } = useDishes()
  const [cat, setCat] = useState('Tümü'), [q, setQ] = useState('')
  const items = dishes.filter(d => (cat === 'Tümü' || d.category === cat) && d.name.toLocaleLowerCase('tr').includes(q.toLocaleLowerCase('tr')))
  return <section>
    <h2>Yemeklerimiz</h2>
    <div className="d-flex flex-wrap gap-2 my-3">
      {['Tümü', ...new Set(dishes.map(d => d.category))].map(c =>
        <button key={c} className={'btn btn-sm rounded-pill ' + (c === cat ? '' : 'btn-outline-secondary bg-transparent text-body')} onClick={() => setCat(c)}>{c}</button>)}
      <input className="form-control w-auto ms-md-auto" placeholder="Yemek ara" aria-label="Yemek ara" value={q} onChange={e => setQ(e.target.value)} />
    </div>
    <p role="status">{status}</p>
    <DishGrid key={cat} items={items} />
    {!status && !items.length && <p>Bu aramaya uyan yemek yok. Başka bir ad deneyin.</p>}
  </section>
}
export const About = () => <section className="two">
  <Reveal><h2>Vizyonumuz</h2><p>Geleneksel Anadolu mutfağını bugünün sofrasına taşıyan, şehrin güvenle anılan restoranı olmak.</p></Reveal>
  <Reveal delay={150}><h2>Misyonumuz</h2><p>Mevsiminde malzeme, temiz mutfak ve içten hizmetle her misafiri evinde hissettirmek.</p></Reveal>
</section>

const slides = ['Anadolu sofrası, her gün taze', 'Meşe kömüründe kebap', 'Taş fırından tatlılar']
const faq = [['Rezervasyon nasıl yapılır?', 'Üye olup Rezervasyon sayfasından tarih ve saat seçin.'],
  ['Vejetaryen seçenek var mı?', 'Zeytinyağlılarımız ve çorbalarımız uygundur; alerjinizi garsonumuza belirtin.'],
  ['Otopark var mı?', 'Misafirlerimiz için ücretsiz vale hizmeti sunuyoruz.']]
export function Home() {
  const { dishes, status } = useDishes()
  const [i, setI] = useState(0), [open, setOpen] = useState(-1)
  useEffect(() => { const t = setInterval(() => setI(x => (x + 1) % slides.length), 5000); return () => clearInterval(t) }, [])
  return <>
    <div className="hero">
      <h1 key={i}>{slides[i]}</h1>
      <p>Her gün 12:00 ile 22:00 arasında sizi bekliyoruz.</p>
      <Link className="btn me-3" to="/rezervasyon">Masa ayırt</Link>
      <Link className="btn btn-outline-light bg-transparent" to="/menu">Menüyü gör</Link>
    </div>
    <div className="tiles" aria-hidden="true" />
    <section><h2 className="mb-4">Şefin önerileri</h2><p role="status">{status}</p><DishGrid items={dishes.slice(0, 3)} /></section>
    <About />
    <section><h2>Sık sorulanlar</h2><div className="accordion">
      {faq.map(([s, c], n) => <div className="accordion-item" key={s}>
        <button className={'accordion-button ' + (open === n ? '' : 'collapsed')} aria-expanded={open === n} onClick={() => setOpen(open === n ? -1 : n)}>{s}</button>
        {open === n && <div className="accordion-body page">{c}</div>}
      </div>)}
    </div></section>
  </>
}
