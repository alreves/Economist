<script setup>
import { ref } from 'vue'
import { logout } from '../auth/authStore'

defineProps({
  user: { type: Object, required: true },
})

const signingOut = ref(false)
const error = ref('')

async function signOut() {
  signingOut.value = true
  error.value = ''

  try {
    await logout()
  } catch (e) {
    error.value = e.message || 'Sign out failed'
  } finally {
    signingOut.value = false
  }
}
</script>

<template>
  <div class="auth-box">
    <span class="auth-user">👤 {{ user.name }}</span>
    <button type="button" :disabled="signingOut" @click="signOut">
      {{ signingOut ? 'Signing out…' : 'Sign out' }}
    </button>
    <p v-if="error" class="auth-error">{{ error }}</p>
  </div>
</template>
