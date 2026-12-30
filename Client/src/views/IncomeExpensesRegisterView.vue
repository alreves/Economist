<script setup>
import { computed, onMounted, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import FilterPanel from '../components/FilterPanel.vue'
import IncomeExpensesRegisterPanel from '../components/IncomeExpensesRegisterPanel.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'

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
const entries = ref([])
const loading = ref(false)
const error = ref('')
const selectedMonth = ref(currentMonth())
const selectedSubdivisionId = ref('')
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const subdivisionOptions = computed(() =>
  subdivisions.value.map((item) => ({ value: item.id, label: item.name })),
)

async function loadWorkspace() {
  loading.value = true
  error.value = ''
  try {
    const [year, month] = selectedMonth.value.split('-').map(Number)
    const workspace = await uiWorkspacesApi.getIncomeExpensesRegister(
      year,
      month,
      selectedSubdivisionId.value,
      sortBy.value,
      sortDirection.value,
    )
    subdivisions.value = workspace.subdivisions
    entries.value = workspace.entries
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function changeSort({ field, direction }) {
  sortBy.value = field
  sortDirection.value = direction
  return loadWorkspace()
}

onMounted(loadWorkspace)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Регистр доходов и расходов</h1>
    </div>

    <FilterPanel>
      <div class="period-controls">
        <div class="form-field">
          <label for="register-month">Календарный месяц</label>
          <input
            id="register-month"
            v-model="selectedMonth"
            type="month"
            required
            @change="loadWorkspace"
          />
        </div>
        <div class="form-field">
          <label for="register-subdivision">Подразделение</label>
          <AppSelect
            id="register-subdivision"
            v-model="selectedSubdivisionId"
            :options="subdivisionOptions"
            empty-label="Все подразделения"
            aria-label="Фильтр по подразделению"
            @change="loadWorkspace"
          />
        </div>
      </div>
    </FilterPanel>

    <IncomeExpensesRegisterPanel
      :entries="entries"
      :loading="loading"
      :error="error"
      :sort-by="sortBy"
      :sort-direction="sortDirection"
      @sort="changeSort"
    />
  </div>
</template>

<style scoped>
.period-controls {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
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
