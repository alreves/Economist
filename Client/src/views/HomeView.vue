<script setup>
import { onMounted, ref } from 'vue'
import { subdivisionsApi } from '../api/subdivisions'

const status = ref('checking')
const error = ref('')

async function checkHealth() {
  status.value = 'checking'
  error.value = ''
  try {
    await subdivisionsApi.health()
    status.value = 'ok'
  } catch (e) {
    status.value = 'down'
    error.value = e.message
  }
}

onMounted(checkHealth)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Dashboard</h1>
      <button @click="checkHealth">Check API status</button>
    </div>

    <div class="card">
      <p>
        API status:
        <strong v-if="status === 'ok'" style="color: #16a34a">online</strong>
        <strong v-else-if="status === 'down'" style="color: #dc2626">offline</strong>
        <span v-else class="muted">checking…</span>
      </p>
      <p v-if="error" class="error">{{ error }}</p>
      <p class="muted">
        Используйте меню слева для управления подразделениями.
      </p>
    </div>
  </div>
</template>
