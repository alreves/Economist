<script setup>
import { computed, onMounted, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import FilterPanel from '../components/FilterPanel.vue'
import IncomeExpensesRegisterPanel from '../components/IncomeExpensesRegisterPanel.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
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

const subdivisions = ref([])
const entries = ref([])
const loading = ref(false)
const error = ref('')
const selectedPeriod = useGlobalPeriod()
const selectedSubdivisionId = ref('')
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const subdivisionOptions = computed(() =>
  subdivisions.value.map((item) => ({ value: item.id, label: item.name })),
)
const filterSummary = computed(() => {
  const subdivision = subdivisions.value.find(
    (item) => String(item.id) === String(selectedSubdivisionId.value),
  )
  return [
    formatPeriodSummary(selectedPeriod.value),
    subdivision ? `Подразделение: ${subdivision.name}` : 'Все подразделения',
  ]
})

async function loadWorkspace(resolveLatest = false) {
  loading.value = true
  error.value = ''
  try {
    const hadPeriod = hasGlobalPeriod()
    const { from, to } = periodQuery(selectedPeriod.value)
    const workspace = await uiWorkspacesApi.getIncomeExpensesRegister(
      null,
      null,
      selectedSubdivisionId.value,
      sortBy.value,
      sortDirection.value,
      from,
      to,
    )
    if (!hadPeriod) acceptWorkspacePeriod(workspace)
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

onMounted(() => loadWorkspace(true))
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Регистр доходов и расходов</h1>
    </div>

    <FilterPanel :summary="filterSummary" table-id="income-expenses-register">
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="income-register-period"
            v-model="selectedPeriod"
            @change="loadWorkspace()"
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
