import { reactive } from 'vue'

const AUTH_BASE = import.meta.env.VITE_AUTH_BASE || ''
const CLIENT_ID = 'economist-web'
const SCOPE = 'openid profile email api offline_access'
const STORAGE_KEY = 'economist.auth'

function redirectUri() {
  return `${window.location.origin}/auth-callback.html`
}

function base64UrlEncode(bytes) {
  let binary = ''
  bytes.forEach((b) => {
    binary += String.fromCharCode(b)
  })
  return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '')
}

function randomString(length = 32) {
  const bytes = new Uint8Array(length)
  crypto.getRandomValues(bytes)
  return base64UrlEncode(bytes)
}

async function sha256Challenge(verifier) {
  const data = new TextEncoder().encode(verifier)
  const digest = await crypto.subtle.digest('SHA-256', data)
  return base64UrlEncode(new Uint8Array(digest))
}

export const authStore = reactive({
  accessToken: '',
  idToken: '',
  refreshToken: '',
  expiresAt: 0,
  user: null,
  initialized: false,
  authenticated: false,
})

export function isAuthenticated() {
  return authStore.authenticated && hasFreshAccessToken()
}

function hasFreshAccessToken() {
  return !!authStore.accessToken && Date.now() < authStore.expiresAt - 30_000
}

function loadStoredAuth() {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY)
    if (raw) {
      const data = JSON.parse(raw)
      authStore.accessToken = data.accessToken || ''
      authStore.idToken = data.idToken || ''
      authStore.refreshToken = data.refreshToken || ''
      authStore.expiresAt = Number(data.expiresAt) || 0
      authStore.user = data.user || null
    }
  } catch {
    // ignore corrupted storage
  }
}

function persist() {
  sessionStorage.setItem(
    STORAGE_KEY,
    JSON.stringify({
      accessToken: authStore.accessToken,
      idToken: authStore.idToken,
      refreshToken: authStore.refreshToken,
      expiresAt: authStore.expiresAt,
      user: authStore.user,
    }),
  )
}

function parseJwt(token) {
  try {
    const payload = token.split('.')[1]
    const normalized = payload.replace(/-/g, '+').replace(/_/g, '/')
    const padded = normalized.padEnd(normalized.length + ((4 - (normalized.length % 4)) % 4), '=')
    const json = decodeURIComponent(
      atob(padded)
        .split('')
        .map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'))
        .join(''),
    )
    return JSON.parse(json)
  } catch {
    return {}
  }
}

function tokenBelongsToUser(user) {
  const token = authStore.idToken || authStore.accessToken
  if (!token) return false

  const claims = parseJwt(token)
  return claims.preferred_username === user.username || claims.name === user.username
}

async function acquireAccessToken() {
  if (authStore.refreshToken) {
    try {
      const token = await requestToken(
        new URLSearchParams({
          grant_type: 'refresh_token',
          client_id: CLIENT_ID,
          refresh_token: authStore.refreshToken,
        }),
      )
      applyToken(token)
      return
    } catch {
      authStore.refreshToken = ''
    }
  }

  const verifier = randomString(48)
  const challenge = await sha256Challenge(verifier)
  const state = randomString(16)

  const code = await authorizeWithHiddenFrame(authorizeUrl(challenge, state), state)
  const token = await requestToken(
    new URLSearchParams({
      grant_type: 'authorization_code',
      client_id: CLIENT_ID,
      redirect_uri: redirectUri(),
      code,
      code_verifier: verifier,
    }),
  )

  applyToken(token)
}

function sessionUser(user) {
  return {
    name: user.displayName || user.userName || 'пользователь',
    username: user.userName || '',
  }
}

async function restoreSession() {
  loadStoredAuth()

  const response = await fetch(`${AUTH_BASE}/api/account/me`, {
    credentials: AUTH_BASE ? 'include' : 'same-origin',
    cache: 'no-store',
  })

  if (response.status === 401) {
    clearAuth()
    authStore.initialized = true
    return false
  }

  if (!response.ok) {
    throw new Error(`Не удалось проверить сессию (код ${response.status}).`)
  }

  const user = sessionUser(await response.json())
  authStore.user = user

  // A new login can replace the server-side identity while sessionStorage
  // still contains the previous user's tokens. Do not reuse those tokens.
  if (!tokenBelongsToUser(user)) {
    authStore.accessToken = ''
    authStore.idToken = ''
    authStore.refreshToken = ''
    authStore.expiresAt = 0
  }

  if (!hasFreshAccessToken()) {
    await acquireAccessToken()
  }

  authStore.user = user
  authStore.authenticated = true
  authStore.initialized = true
  persist()
  return true
}

let initializationPromise = null

/**
 * Validates the server-side login cookie before any part of the SPA is
 * rendered. If the cookie is still valid but the short-lived access token is
 * absent or expired, a new token is obtained through the authorization flow.
 */
export function initializeAuth() {
  if (authStore.initialized) {
    return Promise.resolve(authStore.authenticated && hasFreshAccessToken())
  }

  if (!initializationPromise) {
    initializationPromise = restoreSession().finally(() => {
      initializationPromise = null
    })
  }

  return initializationPromise
}

function clearAuth() {
  authStore.accessToken = ''
  authStore.idToken = ''
  authStore.refreshToken = ''
  authStore.expiresAt = 0
  authStore.user = null
  authStore.initialized = false
  authStore.authenticated = false
  sessionStorage.removeItem(STORAGE_KEY)
}

export function redirectToLogin(returnUrl = `${window.location.pathname}${window.location.search}${window.location.hash}`) {
  const safeReturnUrl =
    typeof returnUrl === 'string' && returnUrl.startsWith('/') && !returnUrl.startsWith('//')
      ? returnUrl
      : '/'

  window.location.replace(`/login?ReturnUrl=${encodeURIComponent(safeReturnUrl)}`)
}

export function invalidateSession() {
  clearAuth()
  redirectToLogin()
}

function authorizeUrl(challenge, state) {
  const params = new URLSearchParams({
    response_type: 'code',
    client_id: CLIENT_ID,
    redirect_uri: redirectUri(),
    scope: SCOPE,
    code_challenge: challenge,
    code_challenge_method: 'S256',
    state,
  })

  return `${AUTH_BASE}/connect/authorize?${params.toString()}`
}

function authorizeWithHiddenFrame(url, expectedState) {
  return new Promise((resolve, reject) => {
    const frame = document.createElement('iframe')
    frame.src = url
    frame.style.display = 'none'
    frame.setAttribute('aria-hidden', 'true')

    const timeout = setTimeout(() => {
      cleanup()
      reject(new Error('Время ожидания аутентификации истекло.'))
    }, 60_000)

    function onMessage(event) {
      if (event.origin !== window.location.origin) return
      if (!event.data || event.data.type !== 'economist-auth') return
      if (event.source && event.source !== frame.contentWindow) return

      cleanup()

      if (event.data.error) {
        reject(new Error(event.data.error_description || event.data.error))
      } else if (event.data.state !== expectedState) {
        reject(new Error('Некорректный параметр состояния.'))
      } else if (!event.data.code) {
        reject(new Error('Сервер не вернул код авторизации.'))
      } else {
        resolve(event.data.code)
      }
    }

    function cleanup() {
      clearTimeout(timeout)
      window.removeEventListener('message', onMessage)
      frame.remove()
    }

    window.addEventListener('message', onMessage)
    document.body.appendChild(frame)
  })
}

function applyToken(token) {
  authStore.accessToken = token.access_token
  authStore.idToken = token.id_token || ''
  authStore.refreshToken = token.refresh_token || ''
  authStore.expiresAt = Date.now() + (token.expires_in ?? 3600) * 1000
  authStore.user = readUser(token)
  persist()
}

async function requestToken(body) {
  const response = await fetch(`${AUTH_BASE}/connect/token`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
  })

  if (!response.ok) {
    let message = `Не удалось получить токен (код ${response.status})`
    try {
      const body = await response.json()
      message = body.error_description || body.error || message
    } catch {
      // ignore
    }
    throw new Error(message)
  }

  return response.json()
}

function readUser(token) {
  const claims = token.id_token ? parseJwt(token.id_token) : parseJwt(token.access_token)
  return {
    name: claims.name || claims.preferred_username || claims.sub || 'пользователь',
    username: claims.preferred_username || claims.sub || '',
  }
}

export async function logout() {
  const response = await fetch(`${AUTH_BASE}/api/account/logout`, {
    method: 'POST',
    credentials: AUTH_BASE ? 'include' : 'same-origin',
  })

  if (!response.ok) {
    throw new Error(`Не удалось выйти (код ${response.status})`)
  }

  clearAuth()
  redirectToLogin('/')
}
