import { authStore, invalidateSession } from '../auth/authStore'

const BASE_URL = '/income-expenses-api/api/income-expenses-inputs'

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
      } else if (body && body.detail) { message = body.detail } else if (body && body.error) {
        message = body.error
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

export const incomeExpensesInputsApi = {
  getByMonth(year, month, subdivisionId = null) {
    const params = new URLSearchParams({ year, month })
    if (subdivisionId !== null && subdivisionId !== undefined && subdivisionId !== '') {
      params.set('subdivisionId', subdivisionId)
    }

    return request(`${BASE_URL}?${params.toString()}`)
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
}
