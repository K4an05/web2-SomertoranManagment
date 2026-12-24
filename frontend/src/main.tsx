import { useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, Routes, Route, NavLink, Navigate, useLocation } from 'react-router-dom'
import { Home, Menu, About } from './pages'
import { Login, Register, Forgot, Reservations } from './auth'
import { DishPage } from './DishPage'
import { Footer } from './ui'
import 'bootstrap/dist/css/bootstrap.min.css'
import './style.css'

function App() {
  const [user, setUser] = useState(localStorage.getItem('name'))
  const [open, setOpen] = useState(false)
  const { pathname } = useLocation()
  useEffect(() => { window.scrollTo(0, 0) }, [pathname])
  const signIn = (d: { name: string; token: string }) => {
    localStorage.setItem('name', d.name); localStorage.setItem('token', d.token); setUser(d.name)
  }
  const links = [['/', 'Anasayfa'], ['/menu', 'Menü'], ['/hakkimizda', 'Vizyon ve misyon'], ['/rezervasyon', 'Rezervasyon']]
  return <>
    <header>
      <NavLink to="/" className="logo">Lezzet Sofrası</NavLink>
      <button className="burger" aria-expanded={open} aria-label="Menüyü aç" onClick={() => setOpen(!open)}>☰</button>
      <nav className={open ? 'open' : ''} onClick={() => setOpen(false)}>
        {links.map(([to, text]) => <NavLink key={to} to={to}>{text}</NavLink>)}
        {user
          ? <button className="link" onClick={() => { localStorage.clear(); setUser(null) }}>Çıkış yap</button>
          : <><NavLink to="/giris">Giriş yap</NavLink><NavLink to="/uye-ol">Üye ol</NavLink></>}
      </nav>
    </header>
    <main key={pathname} className="page">
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/menu" element={<Menu />} />
        <Route path="/menu/:slug" element={<DishPage />} />
        <Route path="/hakkimizda" element={<About />} />
        <Route path="/giris" element={<Login signIn={signIn} />} />
        <Route path="/uye-ol" element={<Register signIn={signIn} />} />
        <Route path="/sifremi-unuttum" element={<Forgot signIn={signIn} />} />
        <Route path="/rezervasyon" element={user ? <Reservations /> : <Navigate to="/giris" />} />
        <Route path="*" element={<Navigate to="/" />} />
      </Routes>
    </main>
    <Footer />
  </>
}
createRoot(document.getElementById('root')!).render(<BrowserRouter><App /></BrowserRouter>)
