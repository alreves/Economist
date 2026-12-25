<script setup>
import { computed, onMounted, ref } from 'vue'
import { incomeExpensesRegisterApi } from '../api/incomeExpensesRegister'
import { subdivisionsApi } from '../api/subdivisions'

const TYPE_LABELS = {
  1: 'Доход',
  2: 'Расход',
}

const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
})

function localDateString(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString(new Date()).slice(0, 7)
}

const entries = ref([])
const subdivisions = ref([])
const loading = ref(false)
const error = ref('')
const selectedMonth = ref(currentMonth())
const selectedSubdivisionId = ref('')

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

function monthParts() {
  const [year, month] = selectedMonth.value.split('-').map(Number)
  return { year, month }
}

async function initialize() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    const [subdivisionItems, monthEntries] = await Promise.all([
      subdivisionsApi.getAll(),
      incomeExpensesRegisterApi.getByMonth(year, month),
    ])
    subdivisions.value = subdivisionItems
    entries.value = monthEntries
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadData() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    entries.value = await incomeExpensesRegisterApi.getByMonth(
      year,
      month,
      selectedSubdivisionId.value,
    )
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Регистр доходов/расходов</h1>
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="period-controls card">
      <div class="form-field">
        <label for="register-month">Календарный месяц</label>
        <input
          id="register-month"
          v-model="selectedMonth"
          type="month"
          required
          @change="loadData"
        />
      </div>
      <div class="form-field">
        <label for="register-subdivision">Подразделение</label>
        <select
          id="register-subdivision"
          v-model="selectedSubdivisionId"
          @change="loadData"
        >
          <option value="">Все подразделения</option>
          <option v-for="subdivision in subdivisions" :key="subdivision.id" :value="subdivision.id">
            {{ subdivision.name }}
          </option>
        </select>
      </div>
    </div>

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
            <th>Ввод</th>
            <th>Дата</th>
            <th>Подразделение</th>
            <th>Статья</th>
            <th>Вид</th>
            <th>Сумма</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="entry in entries" :key="entry.id">
            <td class="nowrap">№{{ entry.inputId }}</td>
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
.period-controls {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
  margin-bottom: 20px;
}

.period-controls .form-field {
  margin-bottom: 0;
}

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
  .period-controls,
  .summary-grid {
    grid-template-columns: 1fr;
  }
}
</style>
