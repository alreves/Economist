import { authStore, invalidateSession } from '../auth/authStore'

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

const characteristicsBaseUrl = '/organization-api/api/subdivision-characteristics'
const documentsBaseUrl = '/organization-api/api/subdivision-characteristic-documents'
const registerBaseUrl = '/organization-api/api/subdivision-characteristic-register'

export const subdivisionCharacteristicsApi = {
  getAll() {
    return request(characteristicsBaseUrl)
  },

  create(payload) {
    return request(characteristicsBaseUrl, {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  update(id, payload) {
    return request(`${characteristicsBaseUrl}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    })
  },

  remove(id) {
    return request(`${characteristicsBaseUrl}/${id}`, { method: 'DELETE' })
  },
}

export const subdivisionCharacteristicDocumentsApi = {
  getAll() {
    return request(documentsBaseUrl)
  },

  create(payload) {
    return request(documentsBaseUrl, {
      method: 'POST',
      body: JSON.stringify(payload),
    })
  },

  update(id, payload) {
    return request(`${documentsBaseUrl}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    })
  },

  remove(id) {
    return request(`${documentsBaseUrl}/${id}`, { method: 'DELETE' })
  },
}

export const subdivisionCharacteristicRegisterApi = {
  get(asOfDate = null, subdivisionId = null, characteristicId = null) {
    const params = new URLSearchParams()
    if (asOfDate) params.set('asOfDate', asOfDate)
    if (subdivisionId) params.set('subdivisionId', subdivisionId)
    if (characteristicId) params.set('characteristicId', characteristicId)
    const query = params.toString()
    return request(query ? `${registerBaseUrl}?${query}` : registerBaseUrl)
  },
}
