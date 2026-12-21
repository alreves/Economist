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
 * Signs the user in with username/password from the in-page JS modal, then
 * completes the authorization-code flow in a hidden frame (no popup window).
 */
export async function loginWithCredentials(userName, password) {
  await signInWithPassword(userName, password)

  const verifier = randomString(48)
  const challenge = await sha256Challenge(verifier)
  const state = randomString(16)

  const code = await authorizeWithHiddenFrame(authorizeUrl(challenge, state), state)
  const token = await exchangeCode(code, verifier)

  applyToken(token)
  return authStore.user
}

async function signInWithPassword(userName, password) {
  const response = await fetch(`${AUTH_BASE}/api/account/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ userName, password }),
  })

  if (!response.ok) {
    let message = `Sign in failed (${response.status})`
    try {
      const body = await response.json()
      message = body.error || message
    } catch {
      // ignore
    }
    throw new Error(message)
  }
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
      reject(new Error('Authentication timed out'))
    }, 60_000)

    function onMessage(event) {
      if (event.origin !== window.location.origin) return
      if (!event.data || event.data.type !== 'economist-auth') return
      if (event.source && event.source !== frame.contentWindow) return

      cleanup()

      if (event.data.error) {
        reject(new Error(event.data.error_description || event.data.error))
      } else if (event.data.state !== expectedState) {
        reject(new Error('Invalid state parameter'))
      } else if (!event.data.code) {
        reject(new Error('No authorization code returned'))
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
