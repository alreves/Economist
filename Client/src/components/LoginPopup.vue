<script setup>
import { ref } from 'vue'
import { loginWithPopup, logout } from '../auth/authStore'

defineProps({
  user: { type: Object, default: null },
})

const busy = ref(false)
const error = ref('')

async function signIn() {
  busy.value = true
  error.value = ''
  try {
    await loginWithPopup()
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
      <button class="primary" :disabled="busy" @click="signIn">
        {{ busy ? 'Signing in…' : 'Sign in' }}
      </button>
    </template>
    <p v-if="error" class="error">{{ error }}</p>
  </div>
</template>
