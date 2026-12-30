<script setup>
import { onMounted, ref } from 'vue'
import FilterPanel from '../components/FilterPanel.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'

function localDateString(date = new Date()) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString().slice(0, 7)
}

const selectedMonth = ref(currentMonth())
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const entries = ref([])
const loading = ref(false)
const error = ref('')

async function loadWorkspace() {
  loading.value = true
  error.value = ''
  try {
    const [year, month] = selectedMonth.value.split('-').map(Number)
    const workspace = await uiWorkspacesApi.getExpenseDistributionRegister(
      year,
      month,
      sortBy.value,
      sortDirection.value,
    )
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
      <h1>Распределение расходов между подразделениями</h1>
    </div>

    <FilterPanel>
      <div class="period-controls">
        <div class="form-field">
          <label for="expense-distribution-register-month">Календарный месяц</label>
          <input
            id="expense-distribution-register-month"
            v-model="selectedMonth"
            type="month"
            required
            @change="loadWorkspace"
          />
        </div>
      </div>
    </FilterPanel>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="card table-card">
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="entries.length">
        <thead>
          <tr>
            <th>
              <SortableTableHeader
                field="SourceSubdivision"
                label="Источник"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>
              <SortableTableHeader
                field="RecipientSubdivision"
                label="Приёмник"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>Уровень</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="entry in entries" :key="entry.id">
            <td>{{ entry.sourceSubdivisionName }}</td>
            <td>{{ entry.recipientSubdivisionName }}</td>
            <td class="level-cell">{{ entry.level ?? '—' }}</td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">За выбранный месяц записей регистра нет.</p>
    </div>
  </div>
</template>

<style scoped>
.period-controls {
  display: grid;
  grid-template-columns: minmax(220px, 360px);
}

.period-controls .form-field {
  margin-bottom: 0;
}

.table-card {
  overflow-x: auto;
}

.level-cell {
  font-variant-numeric: tabular-nums;
  text-align: center;
}
</style>
