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
})

export function isAuthenticated() {
  return !!authStore.accessToken && Date.now() < authStore.expiresAt - 30_000
}

export function currentUser() {
  return authStore.user
}

export function loadAuth() {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY)
    if (raw) {
      const data = JSON.parse(raw)
      Object.assign(authStore, data)
    }
  } catch {
    // ignore corrupted storage
  }
  authStore.initialized = true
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

/**
 * Opens the auth server login page in a popup window and completes the
 * authorization-code flow. Resolves with the token response when done.
 */
export async function loginWithPopup() {
  const verifier = randomString(48)
  const challenge = await sha256Challenge(verifier)
  const state = randomString(16)

  const params = new URLSearchParams({
    response_type: 'code',
    client_id: CLIENT_ID,
    redirect_uri: redirectUri(),
    scope: SCOPE,
    code_challenge: challenge,
    code_challenge_method: 'S256',
    state,
  })

  const url = `${AUTH_BASE}/connect/authorize?${params.toString()}`

  const popup = window.open(url, 'economist-auth', 'width=420,height=580')
  if (!popup) {
    throw new Error('Popup was blocked. Please allow popups for this site.')
  }

  const code = await waitForCallback(popup, state)

  const token = await exchangeCode(code, verifier)

  authStore.accessToken = token.access_token
  authStore.idToken = token.id_token || ''
  authStore.refreshToken = token.refresh_token || ''
  authStore.expiresAt = Date.now() + (token.expires_in ?? 3600) * 1000
  authStore.user = readUser(token)
  persist()

  return authStore.user
}

function waitForCallback(popup, expectedState) {
  return new Promise((resolve, reject) => {
    const origin = window.location.origin
    const timer = setInterval(() => {
      if (popup.closed) {
        clearInterval(timer)
        window.removeEventListener('message', onMessage)
        reject(new Error('Login cancelled'))
        return
      }
      // The popup is cross-origin (auth server), so we poll its location, which only
      // throws once it navigates back to our own origin (the callback page).
      try {
        const href = popup.location.href
        if (href && href.startsWith(origin)) {
          clearInterval(timer)
          window.removeEventListener('message', onMessage)
          const callback = new URL(href)
          const code = callback.searchParams.get('code')
          const state = callback.searchParams.get('state')
          const error = callback.searchParams.get('error')
          popup.close()
          if (error) {
            reject(new Error(callback.searchParams.get('error_description') || error))
            return
          }
          if (state !== expectedState) {
            reject(new Error('Invalid state parameter'))
            return
          }
          if (!code) {
            reject(new Error('No authorization code returned'))
            return
          }
          resolve(code)
        }
      } catch {
        // cross-origin — expected until the popup returns to our origin
      }
    }, 300)

    function onMessage(event) {
      if (event.origin !== origin) return
      if (event.data?.type === 'economist-auth') {
        clearInterval(timer)
        window.removeEventListener('message', onMessage)
        if (event.data.error) {
          reject(new Error(event.data.error))
        } else if (event.data.state !== expectedState) {
          reject(new Error('Invalid state parameter'))
        } else {
          resolve(event.data.code)
        }
      }
    }

    window.addEventListener('message', onMessage)
  })
}

async function exchangeCode(code, verifier) {
  const body = new URLSearchParams({
    grant_type: 'authorization_code',
    client_id: CLIENT_ID,
    redirect_uri: redirectUri(),
    code,
    code_verifier: verifier,
  })

  const response = await fetch(`${AUTH_BASE}/connect/token`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
  })

  if (!response.ok) {
    let message = `Token request failed (${response.status})`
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
    name: claims.name || claims.preferred_username || claims.sub || 'user',
    username: claims.preferred_username || claims.sub || '',
  }
}

export async function logout() {
  authStore.accessToken = ''
  authStore.idToken = ''
  authStore.refreshToken = ''
  authStore.expiresAt = 0
  authStore.user = null
  sessionStorage.removeItem(STORAGE_KEY)
}
