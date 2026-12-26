<script setup>
import { computed, onMounted, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import IncomeExpensesRegisterPanel from '../components/IncomeExpensesRegisterPanel.vue'
import { subdivisionsApi } from '../api/subdivisions'

function localDateString(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString(new Date()).slice(0, 7)
}

const subdivisions = ref([])
const error = ref('')
const selectedMonth = ref(currentMonth())
const selectedSubdivisionId = ref('')
const subdivisionOptions = computed(() =>
  subdivisions.value.map((item) => ({ value: item.id, label: item.name })),
)

async function initialize() {
  try {
    const items = await subdivisionsApi.getAll()
    subdivisions.value = items.filter((item) => !item.isFolder)
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Регистр доходов и расходов</h1>
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="period-controls card">
      <div class="form-field">
        <label for="register-month">Календарный месяц</label>
        <input id="register-month" v-model="selectedMonth" type="month" required />
      </div>
      <div class="form-field">
        <label for="register-subdivision">Подразделение</label>
        <AppSelect
          id="register-subdivision"
          v-model="selectedSubdivisionId"
          :options="subdivisionOptions"
          empty-label="Все подразделения"
          aria-label="Фильтр по подразделению"
        />
      </div>
    </div>

    <IncomeExpensesRegisterPanel
      :month="selectedMonth"
      :subdivision-id="selectedSubdivisionId"
    />
  </div>
</template>

<style scoped>
.period-controls {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
  margin-bottom: 20px;
}

.period-controls .form-field {
  margin-bottom: 0;
}

@media (max-width: 760px) {
  .period-controls {
    grid-template-columns: 1fr;
  }
}
</style>
