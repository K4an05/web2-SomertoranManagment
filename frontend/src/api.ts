export async function api<T = any>(path: string, body?: unknown, method = body ? 'POST' : 'GET'): Promise<T> {
  const token = localStorage.getItem('token')
  const r = await fetch(import.meta.env.VITE_API_URL + '/api' + path, {
    method, body: body ? JSON.stringify(body) : undefined,
    headers: { 'Content-Type': 'application/json', ...(token && { Authorization: `Bearer ${token}` }) },
  })
  if (r.status === 401) { localStorage.clear(); location.href = '/giris' }
  const data = await r.json().catch(() => ({}))
  if (!r.ok) throw new Error(data.message ?? (r.status === 429 ? 'Çok fazla deneme. Bir dakika bekleyin.' : 'İşlem yapılamadı.'))
  return data
}
