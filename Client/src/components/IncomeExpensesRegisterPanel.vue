<script setup>
import { computed } from 'vue'
import SortableTableHeader from './SortableTableHeader.vue'

const TYPE_LABELS = {
  1: 'Доход',
  2: 'Расход',
}

const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
})

const props = defineProps({
  entries: {
    type: Array,
    default: () => [],
  },
  loading: {
    type: Boolean,
    default: false,
  },
  error: {
    type: String,
    default: '',
  },
  summary: {
    type: Object,
    default: null,
  },
  pagination: {
    type: Object,
    default: null,
  },
  sortBy: {
    type: String,
    default: 'Date',
  },
  sortDirection: {
    type: String,
    default: 'Descending',
  },
})

const emit = defineEmits(['sort', 'page'])

const incomeTotal = computed(() =>
  props.summary
    ? Number(props.summary.incomeAmount || 0)
    : sumByType(1),
)
const expenseTotal = computed(() =>
  props.summary
    ? Number(props.summary.expenseAmount || 0)
    : sumByType(2),
)
const balance = computed(() => roundAmount(incomeTotal.value - expenseTotal.value))

function roundAmount(value) {
  return Math.round((value + Number.EPSILON) * 100) / 100
}

function sumByType(typeId) {
  return roundAmount(
    props.entries
      .filter((entry) => entry.typeId === typeId)
      .reduce((total, entry) => total + Number(entry.amount), 0),
  )
}

function formatAmount(value) {
  return amountFormatter.format(Number(value))
}

function formatDate(value) {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('ru-RU')
}

function typeLabel(typeId) {
  return TYPE_LABELS[typeId] || typeId
}

function sourceTypeLabel(entry) {
  if (entry.documentTypeName) return entry.documentTypeName
  if (entry.documentType === 2) return 'Условно-постоянный расход'
  return entry.typeId === 1 ? 'Ввод дохода' : 'Ввод расхода'
}

function sourceTypeClass(entry) {
  if (entry.documentType === 6) return 'source-service-cost-calculation'
  if (entry.documentType === 2) return 'source-fixed-expense'
  return entry.typeId === 1 ? 'source-income-input' : 'source-expense-input'
}

</script>

<template>
  <div>
    <p v-if="error" class="error">{{ error }}</p>

    <div class="summary-grid" aria-label="Итоги регистра за выбранный период">
      <div class="card summary-card">
        <span class="summary-label">Доходы</span>
        <strong class="summary-value amount-income">{{ formatAmount(incomeTotal) }}</strong>
      </div>
      <div class="card summary-card">
        <span class="summary-label">Расходы</span>
        <strong class="summary-value amount-expense">{{ formatAmount(expenseTotal) }}</strong>
      </div>
      <div class="card summary-card">
        <span class="summary-label">Сальдо</span>
        <strong
          class="summary-value"
          :class="balance >= 0 ? 'amount-income' : 'amount-expense'"
        >
          {{ formatAmount(balance) }}
        </strong>
      </div>
    </div>

    <div class="card table-card">
      <DataTableTools
        table-id="income-expenses-register"
        export-name="Регистр доходов и расходов"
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
                @sort="emit('sort', $event)"
              />
            </th>
            <th>
              <SortableTableHeader
                field="Subdivision"
                label="Подразделение"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="emit('sort', $event)"
              />
            </th>
            <th>
              <SortableTableHeader
                field="SourceSubdivision"
                label="Подразделение-источник"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="emit('sort', $event)"
              />
            </th>
            <th>Статья</th>
            <th>Доход / расход</th>
            <th>Вид дохода/расхода</th>
            <th>Сумма</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="entry in entries" :key="entry.id">
            <td>
              <div class="document-source">
                <span class="source-type-badge" :class="sourceTypeClass(entry)">
                  {{ sourceTypeLabel(entry) }}
                </span>
                <span class="nowrap">{{ entry.documentNumber }}</span>
              </div>
            </td>
            <td class="nowrap">{{ formatDate(entry.operationDate) }}</td>
            <td>{{ entry.subdivisionName }}</td>
            <td>{{ entry.sourceSubdivisionName }}</td>
            <td>{{ entry.articleName }}</td>
            <td>
              <span class="type-badge" :class="`type-${entry.typeId}`">
                {{ typeLabel(entry.typeId) }}
              </span>
            </td>
            <td>
              <span
                class="kind-badge"
                :class="entry.incomeExpenseKindId === 2 ? 'kind-indirect' : 'kind-own'"
              >
                {{ entry.incomeExpenseKindName }}
              </span>
            </td>
            <td
              class="amount-cell"
              :class="entry.typeId === 1 ? 'amount-income' : 'amount-expense'"
            >
              {{ formatAmount(entry.amount) }}
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">За выбранный период записей регистра нет.</p>
      <TablePagination
        v-if="pagination"
        :pagination="pagination"
        :disabled="loading"
        @change="emit('page', $event)"
      />
    </div>
  </div>
</template>

<style scoped>
.summary-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
  margin-bottom: 20px;
}

.summary-card {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.summary-label {
  color: var(--muted);
  font-size: 0.85rem;
}

.summary-value {
  font-size: 1.35rem;
  font-variant-numeric: tabular-nums;
}

.table-card {
  overflow-x: auto;
}

.nowrap {
  white-space: nowrap;
}

.document-source {
  display: flex;
  align-items: flex-start;
  flex-direction: column;
  gap: 4px;
  min-width: 180px;
}

.source-type-badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.72rem;
  font-weight: 600;
  white-space: nowrap;
}

.source-income-input {
  background: #dcfce7;
  color: #166534;
}

.source-expense-input {
  background: #fee2e2;
  color: #991b1b;
}

.source-fixed-expense {
  background: #fef3c7;
  color: #92400e;
}

.source-service-cost-calculation {
  background: #e0e7ff;
  color: #3730a3;
}

.kind-badge {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.75rem;
  font-weight: 600;
  white-space: nowrap;
}

.kind-own {
  background: #e2e8f0;
  color: #334155;
}

.kind-indirect {
  background: #f3e8ff;
  color: #7e22ce;
}

.amount-cell {
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.amount-income {
  color: #15803d;
}

.amount-expense {
  color: #b91c1c;
}

@media (max-width: 760px) {
  .summary-grid {
    grid-template-columns: 1fr;
  }
}
</style>
