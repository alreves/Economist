<script setup>
import { computed, onMounted, ref } from 'vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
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

const quantityFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 4,
})

function formatQuantity(value) {
  return quantityFormatter.format(Number(value) || 0)
}

const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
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
    const workspace = await uiWorkspacesApi.getActualServiceQuantitiesRegister(
      null,
      null,
      sortBy.value,
      sortDirection.value,
      from,
      to,
      pagination.page,
      pagination.pageSize,
    )
    if (!hadPeriod) acceptWorkspacePeriod(workspace)
    applyPagination(workspace.pagination)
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
    <PageHeader title="Полные фактически оказанные услуги" />

    <FilterPanel
      :summary="filterSummary"
      table-id="actual-service-quantities-register"
    >
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="actual-register-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="card table-card">
      <DataTableTools
        table-id="actual-service-quantities-register"
        export-name="Полные фактически оказанные услуги"
      />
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
      <p v-else class="muted">За выбранный период записей регистра нет.</p>
      <TablePagination
        :pagination="pagination"
        :disabled="loading"
        @change="changePage"
      />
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
