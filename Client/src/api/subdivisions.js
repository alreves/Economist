const BASE_URL = '/api/subdivision'

async function request(url, options = {}) {
  const response = await fetch(url, {
    headers: { 'Content-Type': 'application/json' },
    ...options,
  })

  if (!response.ok) {
    let message = `Request failed with status ${response.status}`
    try {
      const body = await response.json()
      if (body && body.errors) {
        message = Object.values(body.errors).flat().join(' ')
      } else if (body && body.title) {
        message = body.title
      }
    } catch {
      // ниbody — оставляем статус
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
