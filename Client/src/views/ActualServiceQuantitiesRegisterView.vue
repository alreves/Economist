<script setup>
import { onMounted, ref } from 'vue'
import FilterPanel from '../components/FilterPanel.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'

const quantityFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 4,
})

function localDateString(date = new Date()) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString().slice(0, 7)
}

function formatQuantity(value) {
  return quantityFormatter.format(Number(value) || 0)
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
    const workspace = await uiWorkspacesApi.getActualServiceQuantitiesRegister(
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
      <h1>Полные фактически оказанные услуги</h1>
    </div>

    <FilterPanel>
      <div class="period-controls">
        <div class="form-field">
          <label for="actual-services-register-month">Календарный месяц</label>
          <input
            id="actual-services-register-month"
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
            <th>Документ</th>
            <th>
              <SortableTableHeader
                field="SourceSubdivision"
                label="Подразделение-источник"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>Услуга</th>
            <th>
              <SortableTableHeader
                field="RecipientSubdivision"
                label="Подразделение-получатель"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th class="quantity-column">Количество</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="entry in entries" :key="entry.id">
            <td class="nowrap">{{ entry.sourceDocumentNumber }}</td>
            <td>{{ entry.sourceSubdivisionName }}</td>
            <td>{{ entry.providedServiceName }}</td>
            <td>{{ entry.recipientSubdivisionName }}</td>
            <td class="quantity-cell">{{ formatQuantity(entry.quantity) }}</td>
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

.nowrap {
  white-space: nowrap;
}

.quantity-column {
  width: 150px;
}

.quantity-cell {
  font-variant-numeric: tabular-nums;
  text-align: right;
  white-space: nowrap;
}
</style>
