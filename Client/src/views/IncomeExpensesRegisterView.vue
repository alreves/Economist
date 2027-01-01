<script setup>
import { computed, onMounted, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import FilterPanel from '../components/FilterPanel.vue'
import IncomeExpensesRegisterPanel from '../components/IncomeExpensesRegisterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { useServerPagination } from '../composables/useServerPagination'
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
const summary = ref(null)
const loading = ref(false)
const error = ref('')
const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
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
      pagination.page,
      pagination.pageSize,
    )
    if (!hadPeriod) acceptWorkspacePeriod(workspace)
    applyPagination(workspace.pagination)
    summary.value = workspace.summary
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
  resetPagination()
  return loadWorkspace()
}

function reloadFromFirstPage() {
  resetPagination()
  return loadWorkspace()
}

function changePage(page) {
  pagination.page = page
  return loadWorkspace()
}

onMounted(() => loadWorkspace(true))
</script>

<template>
  <div>
    <PageHeader title="Регистр доходов и расходов" />

    <FilterPanel :summary="filterSummary" table-id="income-expenses-register">
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="income-register-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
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
            @change="reloadFromFirstPage"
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
      :summary="summary"
      :pagination="pagination"
      @sort="changeSort"
      @page="changePage"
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
