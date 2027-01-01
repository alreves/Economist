import { authStore, invalidateSession } from '../auth/authStore'

const BASE_URL = '/user-settings-api/api/user-settings'

async function request(url, options = {}, allowNotFound = false) {
  const token = authStore.accessToken
  const headers = { 'Content-Type': 'application/json', ...(options.headers || {}) }
  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const response = await fetch(url, {
    headers,
    ...options,
  })

  if (response.status === 401) {
    invalidateSession()
    throw new Error('Требуется авторизация. Войдите снова.')
  }

  if (response.status === 404 && allowNotFound) {
    return null
  }

  if (!response.ok) {
    let message = `Ошибка запроса (код ${response.status})`
    try {
      const body = await response.json()
      if (body && body.errors) {
        message = Object.values(body.errors).flat().join(' ')
      } else if (body && body.error) {
        message = body.error
      } else if (body && body.detail) { message = body.detail } else if (body && body.title) {
        message = body.title
      }
    } catch {
      // keep the status message
    }
    throw new Error(message)
  }

  if (response.status === 204) {
    return null
  }

  return response.json()
}

export const userSettingsApi = {
  getAll() {
    return request(BASE_URL)
  },

  get(key) {
    return request(`${BASE_URL}/${encodeURIComponent(key)}`, {}, true)
  },

  set(key, value) {
    return request(`${BASE_URL}/${encodeURIComponent(key)}`, {
      method: 'PUT',
      // Do not lose a preference when the page is reloaded right after it changes.
      keepalive: true,
      body: JSON.stringify(value),
    })
  },

  remove(key) {
    return request(`${BASE_URL}/${encodeURIComponent(key)}`, { method: 'DELETE' })
  },
}
