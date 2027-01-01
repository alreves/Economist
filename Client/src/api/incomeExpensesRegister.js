import { authStore, invalidateSession } from '../auth/authStore'

const BASE_URL = '/register-api/api/register/entries'

async function request(url) {
  const token = authStore.accessToken
  const headers = {}
  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const response = await fetch(url, { headers })

  if (response.status === 401) {
    invalidateSession()
    throw new Error('Требуется авторизация. Войдите снова.')
  }

  if (!response.ok) {
    let message = `Ошибка запроса (код ${response.status})`
    try {
      const body = await response.json()
      if (body && body.detail) {
        message = body.detail
      } else if (body && body.error) {
        message = body.error
      }
    } catch {
      // keep the status message
    }
    throw new Error(message)
  }

  return response.json()
}

export const incomeExpensesRegisterApi = {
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
}
