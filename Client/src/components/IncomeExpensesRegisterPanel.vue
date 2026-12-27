<script setup>
import { computed, ref, watch } from 'vue'
import { incomeExpensesRegisterApi } from '../api/incomeExpensesRegister'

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
  month: {
    type: String,
    required: true,
  },
  subdivisionId: {
    type: [String, Number],
    default: '',
  },
})

const entries = ref([])
const loading = ref(false)
const error = ref('')
let requestSequence = 0

const incomeTotal = computed(() => sumByType(1))
const expenseTotal = computed(() => sumByType(2))
const balance = computed(() => roundAmount(incomeTotal.value - expenseTotal.value))

function roundAmount(value) {
  return Math.round((value + Number.EPSILON) * 100) / 100
}

function sumByType(typeId) {
  return roundAmount(
    entries.value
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
  if (entry.documentType === 2) return 'Условно-постоянный расход'
  return entry.typeId === 1 ? 'Ввод дохода' : 'Ввод расхода'
}

function sourceTypeClass(entry) {
  if (entry.documentType === 2) return 'source-fixed-expense'
  return entry.typeId === 1 ? 'source-income-input' : 'source-expense-input'
}

async function loadData() {
  const sequence = ++requestSequence
  const [year, month] = props.month.split('-').map(Number)
  loading.value = true
  error.value = ''

  try {
    const result = await incomeExpensesRegisterApi.getByMonth(
      year,
      month,
      props.subdivisionId,
    )
    if (sequence === requestSequence) {
      entries.value = result
    }
  } catch (e) {
    if (sequence === requestSequence) {
      error.value = e.message
    }
  } finally {
    if (sequence === requestSequence) {
      loading.value = false
    }
  }
}

watch(
  () => [props.month, props.subdivisionId],
  loadData,
  { immediate: true },
)
</script>

<template>
  <div>
    <p v-if="error" class="error">{{ error }}</p>

    <div class="summary-grid" aria-label="Итоги регистра за выбранный месяц">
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
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="entries.length">
        <thead>
          <tr>
            <th>Документ-источник</th>
            <th>Дата</th>
            <th>Подразделение</th>
            <th>Статья</th>
            <th>Вид</th>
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
            <td>{{ entry.articleName }}</td>
            <td>
              <span class="type-badge" :class="`type-${entry.typeId}`">
                {{ typeLabel(entry.typeId) }}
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
      <p v-else class="muted">За выбранный месяц записей регистра нет.</p>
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
