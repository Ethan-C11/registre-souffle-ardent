export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message)
    this.name = 'ApiError'
  }
}

/** Kept in memory only: closing the register always brings it back to the public pages. */
let secretMode = false

export function setSecretHeader(active: boolean) {
  secretMode = active
}

async function request<T>(method: string, url: string, body?: unknown, signal?: AbortSignal): Promise<T> {
  const headers = new Headers({ 'X-Registre-Request': '1' })
  if (body !== undefined) headers.set('Content-Type', 'application/json')
  if (secretMode) headers.set('X-Registre-Secret', '1')

  const response = await fetch(`/api${url}`, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  })

  if (!response.ok) {
    const problem: { message?: string } = await response.json().catch(() => ({}))
    const fallback =
      response.status === 429 ? 'Les gardes vous prient de patienter un instant.' : "L'encre refuse de prendre."
    throw new ApiError(response.status, problem.message ?? fallback)
  }

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const http = {
  get: <T>(url: string, signal?: AbortSignal) => request<T>('GET', url, undefined, signal),
  post: <T = void>(url: string, body: unknown = {}) => request<T>('POST', url, body),
  put: <T = void>(url: string, body: unknown) => request<T>('PUT', url, body),
  delete: <T = void>(url: string) => request<T>('DELETE', url),
}
