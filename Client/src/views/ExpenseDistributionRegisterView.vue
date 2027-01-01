<script setup>
import { computed, onMounted, ref } from 'vue'
import FilterPanel from '../components/FilterPanel.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import {
  formatPeriodSummary,
  periodQuery,
} from '../utils/period'
import {
  acceptWorkspacePeriod,
  hasGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const selectedPeriod = useGlobalPeriod()
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const entries = ref([])
const loading = ref(false)
const error = ref('')
const filterSummary = computed(() => [formatPeriodSummary(selectedPeriod.value)])

async function loadWorkspace(resolveLatest = false) {
  loading.value = true
  error.value = ''
  try {
    const hadPeriod = hasGlobalPeriod()
    const { from, to } = periodQuery(selectedPeriod.value)
    const workspace = await uiWorkspacesApi.getExpenseDistributionRegister(
      null,
      null,
      sortBy.value,
      sortDirection.value,
      from,
      to,
    )
    if (!hadPeriod) acceptWorkspacePeriod(workspace)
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

onMounted(() => loadWorkspace(true))
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Распределение расходов между подразделениями</h1>
    </div>

    <FilterPanel :summary="filterSummary">
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="distribution-register-period"
            v-model="selectedPeriod"
            @change="loadWorkspace()"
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
      <p v-else class="muted">За выбранный период записей регистра нет.</p>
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
