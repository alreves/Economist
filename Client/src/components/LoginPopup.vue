<script setup>
import { ref } from 'vue'
import { loginWithCredentials, logout } from '../auth/authStore'

defineProps({
  user: { type: Object, default: null },
})

const busy = ref(false)
const error = ref('')
const open = ref(false)
const userName = ref('')
const password = ref('')

function openSignIn() {
  userName.value = ''
  password.value = ''
  error.value = ''
  open.value = true
}

function closeSignIn() {
  if (busy.value) return
  open.value = false
}

async function submit() {
  busy.value = true
  error.value = ''
  try {
    await loginWithCredentials(userName.value, password.value)
    open.value = false
    password.value = ''
  } catch (e) {
    error.value = e.message || 'Sign in failed'
  } finally {
    busy.value = false
  }
}

function signOut() {
  logout()
}
</script>

<template>
  <div class="auth-box">
    <template v-if="user">
      <span class="auth-user">👤 {{ user.name }}</span>
      <button @click="signOut">Sign out</button>
    </template>
    <template v-else>
      <button class="primary" @click="openSignIn">Sign in</button>
    </template>
  </div>

  <Teleport to="body">
    <div v-if="open" class="auth-popup-backdrop" @click.self="closeSignIn">
      <div class="auth-popup" role="dialog" aria-modal="true" aria-labelledby="auth-popup-title">
        <h2 id="auth-popup-title">Sign in</h2>
        <p class="auth-popup-subtitle">Use your Economist account</p>
        <form @submit.prevent="submit">
          <div class="form-field">
            <label for="auth-username">Username</label>
            <input id="auth-username" v-model="userName" autocomplete="username" required autofocus />
          </div>
          <div class="form-field">
            <label for="auth-password">Password</label>
            <input
              id="auth-password"
              v-model="password"
              type="password"
              autocomplete="current-password"
              required
            />
          </div>
          <p v-if="error" class="error">{{ error }}</p>
          <div class="actions auth-popup-actions">
            <button type="submit" class="primary" :disabled="busy">
              {{ busy ? 'Signing in…' : 'Sign in' }}
            </button>
            <button type="button" :disabled="busy" @click="closeSignIn">Cancel</button>
          </div>
        </form>
        <p class="auth-popup-hint">Demo users: admin / user, password: Passw0rd!</p>
      </div>
    </div>
  </Teleport>
</template>

<style scoped>
.auth-popup-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background: rgba(15, 23, 42, 0.45);
}

.auth-popup {
  width: 100%;
  max-width: 340px;
  background: #fff;
  border-radius: 10px;
  padding: 24px;
  box-shadow: 0 20px 50px rgba(0, 0, 0, 0.25);
}

.auth-popup h2 {
  margin: 0 0 4px;
  font-size: 1.25rem;
}

.auth-popup-subtitle {
  margin: 0 0 18px;
  color: #6b7280;
  font-size: 0.9rem;
}

.auth-popup-actions {
  margin-top: 4px;
}

.auth-popup-hint {
  margin: 16px 0 0;
  color: #6b7280;
  font-size: 0.8rem;
}
</style>
