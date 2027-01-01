<script setup>
import { onMounted, ref } from 'vue'
import PageHeader from '../components/PageHeader.vue'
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
    <PageHeader title="Главная">
      <template #actions>
        <button
          class="icon-button page-action"
          type="button"
          title="Проверить статус API"
          aria-label="Проверить статус API"
          @click="checkHealth"
        >
          <i class="fi fi-rr-refresh" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>

    <div class="card">
      <p>
        Статус API:
        <strong v-if="status === 'ok'" style="color: #16a34a">доступен</strong>
        <strong v-else-if="status === 'down'" style="color: #dc2626">недоступен</strong>
        <span v-else class="muted">проверка…</span>
      </p>
      <p v-if="error" class="error">{{ error }}</p>
      <p class="muted">
        Используйте меню слева для управления подразделениями.
      </p>
    </div>
  </div>
</template>
