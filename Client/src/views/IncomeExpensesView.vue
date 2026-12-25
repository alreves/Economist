<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import IncomeExpensesRegisterPanel from '../components/IncomeExpensesRegisterPanel.vue'
import { incomeExpensesInputsApi } from '../api/incomeExpensesInputs'
import { incomeExpensesItemsApi } from '../api/incomeExpensesItems'
import { subdivisionsApi } from '../api/subdivisions'

const route = useRoute()
const router = useRouter()

const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
})

let nextLineKey = 1

function localDateString(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString(new Date()).slice(0, 7)
}

const inputs = ref([])
const subdivisions = ref([])
const articles = ref([])
const loading = ref(false)
const error = ref('')
const formError = ref('')
const saving = ref(false)
const showForm = ref(false)
const editingId = ref(null)
const selectedMonth = ref(currentMonth())
const selectedSubdivisionId = ref('')
const activeDocumentType = ref(route.query.tab === 'register' ? 3 : 1)
const form = reactive({
  operationDate: '',
  subdivisionId: '',
  typeId: 1,
  lines: [],
})

const leafArticles = computed(() => articles.value.filter((x) => !x.isFolder && x.typeId))
const incomeArticles = computed(() => leafArticles.value.filter((x) => x.typeId === 1))
const expenseArticles = computed(() => leafArticles.value.filter((x) => x.typeId === 2))
const incomeInputs = computed(() => inputs.value.filter((input) => input.typeId === 1))
const expenseInputs = computed(() => inputs.value.filter((input) => input.typeId === 2))
const documentSections = computed(() => [
  {
    typeId: 1,
    title: 'Ввод доходов',
    items: incomeInputs.value,
    totalClass: 'amount-income',
    emptyMessage: 'За выбранный месяц вводов доходов нет.',
    canCreate: incomeArticles.value.length > 0,
  },
  {
    typeId: 2,
    title: 'Ввод расходов',
    items: expenseInputs.value,
    totalClass: 'amount-expense',
    emptyMessage: 'За выбранный месяц вводов расходов нет.',
    canCreate: expenseArticles.value.length > 0,
  },
])
const activeDocumentSection = computed(() =>
  documentSections.value.find((section) => section.typeId === activeDocumentType.value)
    ?? documentSections.value[0],
)
const isRegisterTab = computed(() => activeDocumentType.value === 3)
const registerEntryCount = computed(() =>
  inputs.value.reduce((total, input) => total + input.lines.length, 0),
)
const formTitle = computed(() =>
  editingId.value === null
    ? `Новый ввод ${documentTypeName(form.typeId)}`
    : `Редактировать ввод ${documentTypeName(form.typeId)}`,
)
const formTotal = computed(() =>
  roundAmount(
    form.lines.reduce((total, line) => total + (Number(line.amount) || 0), 0),
  ),
)

function roundAmount(value) {
  return Math.round((value + Number.EPSILON) * 100) / 100
}

function formatAmount(value) {
  return amountFormatter.format(Number(value))
}

function formatDate(value) {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('ru-RU')
}

function monthParts() {
  const [year, month] = selectedMonth.value.split('-').map(Number)
  return { year, month }
}

function documentTypeName(typeId) {
  return typeId === 1 ? 'доходов' : 'расходов'
}

function selectTab(typeId) {
  activeDocumentType.value = typeId
  const query = { ...route.query }
  if (typeId === 3) {
    query.tab = 'register'
  } else {
    delete query.tab
  }
  router.replace({ query })
}

function articlesForType(typeId) {
  return typeId === 1 ? incomeArticles.value : expenseArticles.value
}

function createLine() {
  return {
    key: nextLineKey++,
    id: null,
    articleId: articlesForType(form.typeId)[0]?.id || '',
    amount: '',
  }
}

function addLine() {
  form.lines.push(createLine())
}

function removeLine(index) {
  if (form.lines.length > 1) {
    form.lines.splice(index, 1)
  }
}

async function initialize() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    const [subdivisionItems, articleItems, monthInputs] = await Promise.all([
      subdivisionsApi.getAll(),
      incomeExpensesItemsApi.getAll(),
      incomeExpensesInputsApi.getByMonth(year, month),
    ])
    subdivisions.value = subdivisionItems.filter((item) => !item.isFolder)
    articles.value = articleItems
    inputs.value = monthInputs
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
    inputs.value = await incomeExpensesInputsApi.getByMonth(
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

function openCreate(typeId) {
  const today = localDateString(new Date())

  editingId.value = null
  form.typeId = typeId
  form.operationDate = today.startsWith(selectedMonth.value)
    ? today
    : `${selectedMonth.value}-01`
  form.subdivisionId =
    selectedSubdivisionId.value || subdivisions.value[0]?.id || ''
  form.lines = [createLine()]
  formError.value = ''
  showForm.value = true
}

function openEdit(input) {
  editingId.value = input.id
  activeDocumentType.value = input.typeId
  form.typeId = input.typeId
  form.operationDate = input.operationDate
  form.subdivisionId = input.subdivisionId
  form.lines = input.lines.map((line) => ({
    key: nextLineKey++,
    id: line.id,
    articleId: line.articleId,
    amount: line.amount,
  }))
  formError.value = ''
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
  formError.value = ''
  form.lines = []
}

async function save() {
  if (!form.operationDate || !form.subdivisionId) {
    formError.value = 'Укажите дату и подразделение.'
    return
  }

  for (let index = 0; index < form.lines.length; index += 1) {
    const line = form.lines[index]
    const amount = Number(line.amount)
    if (!line.articleId || !Number.isFinite(amount) || amount <= 0) {
      formError.value = `Заполните статью и сумму в строке ${index + 1}.`
      return
    }
  }

  saving.value = true
  formError.value = ''
  const payload = {
    subdivisionId: Number(form.subdivisionId),
    typeId: form.typeId,
    operationDate: form.operationDate,
    lines: form.lines.map((line) => ({
      id: line.id,
      articleId: Number(line.articleId),
      amount: Number(line.amount),
    })),
  }

  try {
    const saved =
      editingId.value === null
        ? await incomeExpensesInputsApi.create(payload)
        : await incomeExpensesInputsApi.update(editingId.value, payload)

    closeForm()
    selectedMonth.value = saved.operationDate.slice(0, 7)
    if (
      selectedSubdivisionId.value &&
      Number(selectedSubdivisionId.value) !== saved.subdivisionId
    ) {
      selectedSubdivisionId.value = ''
    }
    await loadData()
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(input) {
  if (
    !confirm(
      `Удалить ввод от ${formatDate(input.operationDate)} для «${input.subdivisionName}»? Записи регистра также будут удалены.`,
    )
  ) {
    return
  }

  error.value = ''
  try {
    await incomeExpensesInputsApi.remove(input.id)
    await loadData()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)

watch(
  () => route.query.tab,
  (tab) => {
    if (tab === 'register') {
      activeDocumentType.value = 3
    } else if (activeDocumentType.value === 3) {
      activeDocumentType.value = 1
    }
  },
)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Доходы и расходы</h1>
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="period-controls card">
      <div class="form-field">
        <label for="record-month">Календарный месяц</label>
        <input
          id="record-month"
          v-model="selectedMonth"
          type="month"
          required
          @change="loadData"
        />
      </div>
      <div class="form-field">
        <label for="record-subdivision-filter">Подразделение</label>
        <select
          id="record-subdivision-filter"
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

    <Teleport to="body">
      <div
        v-if="showForm"
        class="record-modal-backdrop"
        @click.self="!saving && closeForm()"
      >
        <div
          class="record-modal card"
          role="dialog"
          aria-modal="true"
          aria-labelledby="input-modal-title"
        >
          <div class="modal-header">
            <h2 id="input-modal-title" class="form-title">{{ formTitle }}</h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="saving"
              @click="closeForm"
            >
              ×
            </button>
          </div>

          <p v-if="formError" class="error">{{ formError }}</p>
      <p v-if="!articlesForType(form.typeId).length" class="error">
        Сначала создайте хотя бы одну статью для ввода {{ documentTypeName(form.typeId) }}.
      </p>
      <p v-if="!subdivisions.length" class="error">
        Сначала создайте хотя бы одно подразделение.
      </p>
      <form @submit.prevent="save">
        <div class="input-header-grid">
          <div class="form-field">
            <label for="input-date">Дата операций</label>
            <input id="input-date" v-model="form.operationDate" type="date" required />
          </div>
          <div class="form-field">
            <label for="input-subdivision">Подразделение</label>
            <select id="input-subdivision" v-model.number="form.subdivisionId" required>
              <option disabled value="">Выберите подразделение</option>
              <option v-for="subdivision in subdivisions" :key="subdivision.id" :value="subdivision.id">
                {{ subdivision.name }}
              </option>
            </select>
          </div>
        </div>

        <div class="lines-toolbar">
          <h3>Строки ввода</h3>
          <button
            class="icon-button"
            type="button"
            title="Добавить строку"
            aria-label="Добавить строку"
            :disabled="!articlesForType(form.typeId).length || form.lines.length >= 100"
            @click="addLine"
          >
            ➕
          </button>
        </div>

        <div class="input-lines-wrap">
          <table class="input-lines-table">
            <thead>
              <tr>
                <th scope="col">Статья</th>
                <th class="line-amount-column" scope="col">Сумма, ₽</th>
                <th class="line-action-column" scope="col" aria-label="Действия"></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(line, index) in form.lines" :key="line.key">
                <td>
                  <select
                    v-model.number="line.articleId"
                    :aria-label="`Статья в строке ${index + 1}`"
                    required
                  >
                    <option disabled value="">Выберите статью</option>
                    <option
                      v-for="article in articlesForType(form.typeId)"
                      :key="article.id"
                      :value="article.id"
                    >
                      {{ article.name }}
                    </option>
                  </select>
                </td>
                <td>
                  <input
                    v-model="line.amount"
                    :aria-label="`Сумма в строке ${index + 1}`"
                    type="number"
                    min="0.01"
                    max="999999999999.99"
                    step="0.01"
                    required
                  />
                </td>
                <td class="line-action-cell">
                  <button
                    class="icon-button danger remove-line"
                    type="button"
                    title="Удалить строку"
                    aria-label="Удалить строку"
                    :disabled="form.lines.length === 1"
                    @click="removeLine(index)"
                  >
                    🗑️
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="form-footer">
          <div class="form-totals">
            <span>
              Итого:
              <strong :class="form.typeId === 1 ? 'amount-income' : 'amount-expense'">
                {{ formatAmount(formTotal) }}
              </strong>
            </span>
          </div>
          <div class="actions">
            <button
              type="submit"
              class="primary"
              :disabled="saving || !articlesForType(form.typeId).length || !subdivisions.length"
            >
              {{ saving ? 'Сохранение…' : 'Ок' }}
            </button>
            <button type="button" :disabled="saving" @click="closeForm">Отмена</button>
          </div>
        </div>
      </form>
        </div>
      </div>
    </Teleport>

    <div class="document-tabs" role="tablist" aria-label="Документы ввода">
      <button
        v-for="section in documentSections"
        :id="`document-tab-${section.typeId}`"
        :key="section.typeId"
        class="document-tab"
        :class="{ active: section.typeId === activeDocumentType }"
        type="button"
        role="tab"
        :aria-selected="section.typeId === activeDocumentType"
        :aria-controls="`document-panel-${section.typeId}`"
        @click="selectTab(section.typeId)"
      >
        <span>{{ section.title }}</span>
        <span class="tab-count">{{ section.items.length }}</span>
      </button>
      <button
        id="document-tab-register"
        class="document-tab"
        :class="{ active: isRegisterTab }"
        type="button"
        role="tab"
        :aria-selected="isRegisterTab"
        aria-controls="document-panel-register"
        @click="selectTab(3)"
      >
        <span>Регистр</span>
        <span class="tab-count">{{ registerEntryCount }}</span>
      </button>
    </div>

    <IncomeExpensesRegisterPanel
      v-if="isRegisterTab"
      id="document-panel-register"
      class="register-tab"
      role="tabpanel"
      aria-labelledby="document-tab-register"
      :month="selectedMonth"
      :subdivision-id="selectedSubdivisionId"
    />

    <section
      v-else
      :id="`document-panel-${activeDocumentSection.typeId}`"
      class="card table-card document-section"
      role="tabpanel"
      :aria-labelledby="`document-tab-${activeDocumentSection.typeId}`"
    >
      <div class="document-section-header">
        <h2>{{ activeDocumentSection.title }}</h2>
        <button
          class="icon-button page-action primary"
          type="button"
          :title="`Создать ввод ${documentTypeName(activeDocumentSection.typeId)}`"
          :aria-label="`Создать ввод ${documentTypeName(activeDocumentSection.typeId)}`"
          :disabled="!activeDocumentSection.canCreate || !subdivisions.length"
          @click="openCreate(activeDocumentSection.typeId)"
        >
          ➕
        </button>
      </div>

      <p v-if="!activeDocumentSection.canCreate" class="muted document-note">
        Нет доступных статей для ввода {{ documentTypeName(activeDocumentSection.typeId) }}.
      </p>
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="activeDocumentSection.items.length">
        <thead>
          <tr>
            <th>Дата</th>
            <th>Подразделение</th>
            <th>Автор</th>
            <th>Последний редактор</th>
            <th>Строк</th>
            <th>Сумма</th>
            <th style="width: 110px">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="input in activeDocumentSection.items" :key="input.id">
            <td class="nowrap">{{ formatDate(input.operationDate) }}</td>
            <td>{{ input.subdivisionName }}</td>
            <td>{{ input.createdBy || '—' }}</td>
            <td>{{ input.updatedBy || '—' }}</td>
            <td>{{ input.lines.length }}</td>
            <td :class="activeDocumentSection.totalClass">{{ formatAmount(input.total) }}</td>
            <td>
              <div class="actions">
                <button
                  class="icon-button"
                  type="button"
                  title="Редактировать ввод"
                  aria-label="Редактировать ввод"
                  @click="openEdit(input)"
                >
                  ✏️
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить ввод"
                  aria-label="Удалить ввод"
                  @click="remove(input)"
                >
                  🗑️
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">{{ activeDocumentSection.emptyMessage }}</p>
    </section>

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

.record-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1000;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  overflow-y: auto;
  background: rgba(15, 23, 42, 0.5);
}

.record-modal {
  width: min(900px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
}

.form-title {
  margin: 0;
  font-size: 1.1rem;
}

.modal-close {
  font-size: 1.25rem;
}

.input-header-grid {
  display: grid;
  grid-template-columns: 180px minmax(220px, 1fr);
  gap: 16px;
}

.lines-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin: 4px 0 10px;
}

.lines-toolbar h3 {
  margin: 0;
  font-size: 0.95rem;
}

.input-lines-wrap {
  overflow-x: auto;
  border: 1px solid var(--border);
  border-radius: 8px;
}

.input-lines-table {
  min-width: 520px;
  table-layout: fixed;
}

.input-lines-table th {
  padding: 6px 8px;
  background: #f8fafc;
}

.input-lines-table td {
  padding: 5px 8px;
  vertical-align: middle;
}

.input-lines-table tbody tr:last-child td {
  border-bottom: 0;
}

.input-lines-table select,
.input-lines-table input {
  height: 32px;
  padding: 5px 8px;
}

.line-amount-column {
  width: 180px;
}

.line-action-column {
  width: 42px;
}

.line-action-cell {
  text-align: right;
}

.remove-line {
  flex-shrink: 0;
}

.form-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-top: 16px;
}

.form-totals {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
  color: var(--muted);
  font-size: 0.9rem;
}

.document-tabs {
  display: flex;
  align-items: flex-end;
  gap: 4px;
  padding-left: 4px;
  border-bottom: 1px solid var(--border);
}

.register-tab {
  padding-top: 20px;
}

.document-tab {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  margin-bottom: -1px;
  padding: 9px 16px;
  border: 1px solid transparent;
  border-radius: 8px 8px 0 0;
  background: transparent;
  color: var(--muted);
  font-weight: 500;
}

.document-tab:hover {
  color: var(--text);
  background: #f3f4f6;
}

.document-tab.active {
  border-color: var(--border);
  border-bottom-color: var(--card);
  background: var(--card);
  color: var(--text);
  font-weight: 600;
}

.tab-count {
  min-width: 20px;
  padding: 1px 6px;
  border-radius: 999px;
  background: #e5e7eb;
  color: #4b5563;
  font-size: 0.75rem;
  line-height: 1.4;
  text-align: center;
}

.document-tab.active .tab-count {
  background: var(--accent);
  color: #fff;
}

.document-section {
  border-top-left-radius: 0;
  border-top-right-radius: 0;
}

.document-section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 12px;
}

.document-section-header h2 {
  margin: 0;
  font-size: 1.15rem;
}

.document-note {
  margin: 0 0 12px;
  font-size: 0.9rem;
}

.table-card {
  overflow-x: auto;
}

.nowrap {
  white-space: nowrap;
}

.amount-income {
  color: #15803d;
}

.amount-expense {
  color: #b91c1c;
}

@media (max-width: 1000px) {
  .input-header-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 760px) {
  .period-controls {
    grid-template-columns: 1fr;
  }

  .record-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .form-footer {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
