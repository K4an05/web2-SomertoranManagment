import { ReactNode, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import type { Dish } from './dishes'

// Ekrana girince yumuşakça beliren sarmalayıcı
export function Reveal({ children, className = '', delay = 0 }: { children: ReactNode; className?: string; delay?: number }) {
  const ref = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const o = new IntersectionObserver(([e]) => { if (e.isIntersecting) { e.target.classList.add('in'); o.disconnect() } })
    o.observe(ref.current!); return () => o.disconnect()
  }, [])
  return <div ref={ref} className={'reveal ' + className} style={{ transitionDelay: delay + 'ms' }}>{children}</div>
}
export function Photo({ dish }: { dish: Dish }) {
  const [missing, setMissing] = useState(false)
  return <div className="photo ratio ratio-4x3">{missing || !dish.imageUrl
    ? <span className="d-flex align-items-center justify-content-center">{dish.name} görseli</span>
    : <img src={dish.imageUrl} alt={dish.name} onError={() => setMissing(true)} />}</div>
}
export const DishGrid = ({ items }: { items: Dish[] }) => <div className="row g-4">
  {items.map((d, i) => <Reveal key={d.slug} className="col-12 col-sm-6 col-lg-4" delay={(i % 3) * 120}>
    <Link to={'/menu/' + d.slug} className="dish card h-100 text-decoration-none">
      <Photo dish={d} />
      <div className="card-body"><h3 className="h5">{d.name}<span>{d.price} ₺</span></h3><p className="mb-0">{d.info}</p></div>
    </Link>
  </Reveal>)}
</div>
export function Footer() {
  const [show, setShow] = useState(false)
  useEffect(() => {
    const f = () => setShow(window.scrollY > 400)
    window.addEventListener('scroll', f); return () => window.removeEventListener('scroll', f)
  }, [])
  return <footer className="p-5">
    <div className="row g-4">
      <div className="col-md-4"><h3 className="h5">Lezzet Sofrası</h3><p>Anadolu mutfağı, her gün taze.</p></div>
      <div className="col-md-4"><h3 className="h5">İletişim</h3><p>Örnek Mah. Çınar Sok. No: 12<br />0 (212) 000 00 00<br />merhaba@ornek.com</p></div>
      <div className="col-md-4"><h3 className="h5">Çalışma saatleri</h3><p>Her gün 12:00 - 22:00</p></div>
    </div>
    {show && <button className="btn top" aria-label="Yukarı çık" onClick={() => window.scrollTo({ top: 0, behavior: 'smooth' })}>↑</button>}
  </footer>
}
