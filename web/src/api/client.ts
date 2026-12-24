import { auth } from '../auth/auth'

// Thin fetch wrapper: every screen talks to the .NET API through these helpers, never to the database.

const BASE = import.meta.env.VITE_API_BASE ?? '/api'

export class ApiError extends Error {
  status: number
  title: string
  constructor(status: number, title: string, detail: string) {
    super(detail || title)
    this.status = status
    this.title = title
  }
}

async function request<T>(method: string, path: string, body?: unknown, isForm = false): Promise<T> {
  const headers = await auth.headers()
  if (auth.entityId) headers['X-Legal-Entity'] = auth.entityId
  if (body !== undefined && !isForm) headers['Content-Type'] = 'application/json'

  const res = await fetch(BASE + path, {
    method,
    headers,
    body: body === undefined ? undefined : isForm ? (body as FormData) : JSON.stringify(body),
  })
  if (res.status === 401) await auth.expire()
  if (!res.ok) {
    let title = res.statusText, detail = ''
    try { const p = await res.json(); title = p.title ?? title; detail = p.detail ?? '' } catch { /* not JSON */ }
    throw new ApiError(res.status, title, detail)
  }
  if (res.status === 204) return undefined as T
  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const api = {
  get: <T>(path: string) => request<T>('GET', path),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, body ?? {}),
  put: <T>(path: string, body: unknown) => request<T>('PUT', path, body),
  del: (path: string) => request<void>('DELETE', path),
  upload: <T>(path: string, form: FormData) => request<T>('POST', path, form, true),
}
