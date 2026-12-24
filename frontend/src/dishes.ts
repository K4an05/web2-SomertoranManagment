import { useEffect, useState } from 'react'
import { api } from './api'

export type Dish = { slug: string; name: string; category: string; price: number; minutes: number; info: string
  imageUrl: string | null; ingredients: string[]; steps: string[] }

// Yemekleri API'den (veritabanından) alır
export function useDishes() {
  const [dishes, setDishes] = useState<Dish[]>([])
  const [status, setStatus] = useState('Yemekler yükleniyor…')
  useEffect(() => {
    api<Dish[]>('/dishes')
      .then(d => { setDishes(d); setStatus('') })
      .catch(() => setStatus('Yemekler yüklenemedi. Sayfayı yenileyin.'))
  }, [])
  return { dishes, status }
}
