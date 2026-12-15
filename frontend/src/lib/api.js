export const apiBase = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5080/api').replace(/\/$/, '')

export async function apiRequest(path, { token, method = 'GET', body, signal } = {}) {
  const headers = new Headers()
  if (token) headers.set('Authorization', `Bearer ${token}`)
  const isImage = body instanceof Blob
  if (body !== undefined) headers.set('Content-Type', isImage ? body.type : 'application/json')

  let response
  try {
    response = await fetch(`${apiBase}${path}`, {
      method,
      headers,
      body: body === undefined || isImage ? body : JSON.stringify(body),
      signal,
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new Error(`Cannot reach the ExamSphere API at ${apiBase}.`)
  }

  const payload = response.status === 204 ? null : await response.json().catch(() => null)
  if (!response.ok) {
    throw new Error(payload?.detail || payload?.title || `Request failed (${response.status}).`)
  }
  return payload
}

export function formatDate(value) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.valueOf()) ? '—' : date.toLocaleString()
}

export function localDateTimeToUtc(value) {
  return value ? new Date(value).toISOString() : null
}
