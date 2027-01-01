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

const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const entries = ref([])
const loading = ref(false)
const error = ref('')
const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})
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

function formatDate(value) {
  if (!value) return '—'
  const [year, month, day] = String(value).split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(month) || !Number.isFinite(day)) {
    return '—'
  }
  return dateFormatter.format(new Date(year, month - 1, day))
}

function sourceDocumentClass(document) {
  if (document.sourceDocumentType === 'ActualServiceQuantityDocument') {
    return 'actual-service'
  }
  if (document.sourceDocumentType === 'SubdivisionServiceProvisionDocument') {
    return 'service-provision'
  }
  return ''
}

onMounted(() => loadWorkspace(true))
</script>

<template>
  <div>
    <PageHeader title="Распределение расходов между подразделениями" />

    <FilterPanel
      :summary="filterSummary"
      table-id="expense-distribution-register"
    >
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="distribution-register-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="card table-card">
      <DataTableTools
        table-id="expense-distribution-register"
        export-name="Распределение расходов между подразделениями"
      />
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="entries.length">
        <thead>
          <tr>
            <th>Документ-источник</th>
            <th>
              <SortableTableHeader
                field="Date"
                label="Дата"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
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
            <td>
              <div v-if="entry.sourceDocuments?.length" class="document-source">
                <div
                  v-for="document in entry.sourceDocuments"
                  :key="`${document.sourceDocumentType}-${document.sourceDocumentNumber}`"
                  class="source-document"
                >
                  <span
                    class="source-type-badge"
                    :class="sourceDocumentClass(document)"
                  >
                    {{ document.sourceDocumentTypeName }}
                  </span>
                  <span class="document-number">{{ document.sourceDocumentNumber }}</span>
                </div>
              </div>
              <span v-else>—</span>
            </td>
            <td class="nowrap">{{ formatDate(entry.periodMonth) }}</td>
            <td>{{ entry.sourceSubdivisionName }}</td>
            <td>{{ entry.recipientSubdivisionName }}</td>
            <td class="level-cell">{{ entry.level ?? '—' }}</td>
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

.document-source {
  display: flex;
  align-items: flex-start;
  flex-direction: column;
  gap: 8px;
  min-width: 250px;
}

.source-document {
  display: flex;
  align-items: flex-start;
  flex-direction: column;
  gap: 3px;
}

.source-type-badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.72rem;
  font-weight: 600;
  line-height: 1.35;
  white-space: nowrap;
}

.source-type-badge.service-provision {
  background: #dbeafe;
  color: #1d4ed8;
}

.source-type-badge.actual-service {
  background: #ccfbf1;
  color: #0f766e;
}

.document-number {
  color: #475569;
  font-size: 0.78rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.nowrap {
  white-space: nowrap;
}

.level-cell {
  font-variant-numeric: tabular-nums;
  text-align: center;
}
</style>
