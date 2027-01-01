import { authStore, invalidateSession } from '../auth/authStore'

const BASE_URL = '/organization-api/api/subdivision'

async function request(url, options = {}) {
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
      // no body — keep the status message
    }
    throw new Error(message)
  }

  if (response.status === 204) {
    return null
  }

  return response.json()
}

export const subdivisionsApi = {
  getAll() {
    return request(BASE_URL)
  },

  getChildren(parentId) {
    const params = new URLSearchParams()
    if (parentId !== null && parentId !== undefined) {
      params.set('parentId', parentId)
    }
    const query = params.toString()
    return request(`${BASE_URL}/children${query ? `?${query}` : ''}`)
  },

  getPath(id) {
    return request(`${BASE_URL}/${id}/path`)
  },

  getById(id) {
    return request(`${BASE_URL}/${id}`)
  },

  create(payload) {
    return request(BASE_URL, {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  update(id, payload) {
    return request(`${BASE_URL}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    })
  },

  remove(id) {
    return request(`${BASE_URL}/${id}`, { method: 'DELETE' })
  },

  health() {
    return request('/health')
  },
}

