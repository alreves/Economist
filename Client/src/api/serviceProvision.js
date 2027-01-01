import { authStore, invalidateSession } from '../auth/authStore'

const BASE_URL = '/service-provision-api/api/subdivision-service-provision-documents'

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

export const serviceProvisionApi = {
  getByMonth(year, month) {
    const params = new URLSearchParams({ year, month })
    return request(`${BASE_URL}?${params.toString()}`)
  },

  getById(id) {
    return request(`${BASE_URL}/${id}`)
  },

  getRecentSubdivisions(limit = 5) {
    const params = new URLSearchParams({ limit })
    return request(`${BASE_URL}/recent-subdivisions?${params.toString()}`)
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
}
