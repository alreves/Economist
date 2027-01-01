<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { incomeExpensesInputsApi } from '../api/incomeExpensesInputs'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { useServerPagination } from '../composables/useServerPagination'
import {
  formatPeriodSummary,
  localDateString,
  periodQuery,
} from '../utils/period'
import {
  acceptWorkspacePeriod,
  hasGlobalPeriod,
  setGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const amountFormatter = new Intl.NumberFormat('ru-RU', {
  style: 'currency',
  currency: 'RUB',
  minimumFractionDigits: 2,
})

let nextLineKey = 1

const inputs = ref([])
const typeCounts = reactive({ incomeCount: 0, expenseCount: 0 })
const formOptions = ref({ articles: [], subdivisions: [] })
const filterSubdivisions = ref([])
const loading = ref(false)
const error = ref('')
const formError = ref('')
const formLoading = ref(false)
const saving = ref(false)
const showForm = ref(false)
const editingId = ref(null)
const editingNumber = ref('')
const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const selectedSubdivisionId = ref('')
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const activeDocumentType = ref(1)
const form = reactive({
  operationDate: '',
  subdivisionId: '',
  typeId: 1,
  createdBy: '',
  updatedBy: '',
  lines: [],
})
let formRequestId = 0

const incomeInputs = computed(() => inputs.value.filter((input) => input.typeId === 1))
const expenseInputs = computed(() => inputs.value.filter((input) => input.typeId === 2))
const documentSections = computed(() => [
  {
    typeId: 1,
    title: 'Ввод доходов',
    items: incomeInputs.value,
    count: typeCounts.incomeCount,
    totalClass: 'amount-income',
    emptyMessage: 'За выбранный период вводов доходов нет.',
  },
  {
    typeId: 2,
    title: 'Ввод расходов',
    items: expenseInputs.value,
    count: typeCounts.expenseCount,
    totalClass: 'amount-expense',
    emptyMessage: 'За выбранный период вводов расходов нет.',
  },
])
const activeDocumentSection = computed(() =>
  documentSections.value.find((section) => section.typeId === activeDocumentType.value)
    ?? documentSections.value[0],
)
const filterSummary = computed(() => {
  const subdivision = filterSubdivisions.value.find(
    (item) => String(item.id) === String(selectedSubdivisionId.value),
  )
  return [
    formatPeriodSummary(selectedPeriod.value),
    subdivision ? `Подразделение: ${subdivision.name}` : 'Все подразделения',
  ]
})
const subdivisionSelectOptions = computed(() =>
  formOptions.value.subdivisions.map((item) => ({ value: item.id, label: item.name })),
)
const subdivisionFilterOptions = computed(() =>
  filterSubdivisions.value.map((item) => ({ value: item.id, label: item.name })),
)
const articleSelectOptions = computed(() =>
  formOptions.value.articles.map((item) => ({ value: item.id, label: item.name })),
)
const formTitle = computed(() =>
  editingId.value === null
    ? `Новый ввод ${documentTypeName(form.typeId)}`
    : `Редактировать ввод ${documentTypeName(form.typeId)} ${editingNumber.value}`,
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

function documentTypeName(typeId) {
  return typeId === 1 ? 'доходов' : 'расходов'
}

function createLine(articleId = null, amount = '') {
  return {
    key: nextLineKey++,
    id: null,
    articleId: articleId ?? formOptions.value.articles[0]?.id ?? '',
    amount,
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
    const hadPeriod = hasGlobalPeriod()
    const { from, to } = periodQuery(selectedPeriod.value)
    const workspace = await uiWorkspacesApi.getIncomeExpenses(
      null,
      null,
      null,
      sortBy.value,
      sortDirection.value,
      from,
      to,
    )
    if (!hadPeriod) acceptWorkspacePeriod(workspace)
    inputs.value = workspace.inputs
    filterSubdivisions.value = workspace.subdivisions ?? []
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
    const { from, to } = periodQuery(selectedPeriod.value)
    const workspace = await uiWorkspacesApi.getIncomeExpenses(
      null,
      null,
      selectedSubdivisionId.value,
      sortBy.value,
      sortDirection.value,
      from,
      to,
      pagination.page,
      pagination.pageSize,
      activeDocumentType.value,
    )
    applyPagination(workspace.pagination)
    typeCounts.incomeCount = workspace.incomeCount
    typeCounts.expenseCount = workspace.expenseCount
    inputs.value = workspace.inputs
    filterSubdivisions.value = workspace.subdivisions ?? []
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
  return loadData()
}

function reloadFromFirstPage() {
  resetPagination()
  return loadData()
}

function selectDocumentType(typeId) {
  if (activeDocumentType.value === typeId) return
  activeDocumentType.value = typeId
  resetPagination()
  void loadData()
}

function changePage(page) {
  pagination.page = page
  return loadData()
}

function openCreate(typeId) {
  const today = localDateString(new Date())
  const operationDate = today.startsWith(selectedPeriod.value.from)
    ? today
    : `${selectedPeriod.value.from}-01`
  return openForm(null, typeId, operationDate)
}

function openEdit(input) {
  activeDocumentType.value = input.typeId
  return openForm(input.id, input.typeId)
}

async function openForm(inputId, typeId, operationDate = null) {
  const requestId = ++formRequestId
  editingId.value = inputId
  editingNumber.value = ''
  formError.value = ''
  formLoading.value = true
  showForm.value = true

  try {
    const data = await uiWorkspacesApi.getIncomeExpensesForm(
      inputId,
      typeId,
      operationDate,
    )
    if (requestId !== formRequestId) return
    formOptions.value = {
      articles: data.articles,
      subdivisions: data.subdivisions,
    }
    editingId.value = data.id
    editingNumber.value = data.documentNumber || ''
    form.typeId = data.typeId
    form.operationDate = data.operationDate
    form.subdivisionId = data.subdivisionId ?? ''
    form.createdBy = data.createdBy ?? ''
    form.updatedBy = data.updatedBy ?? ''
    form.lines = data.lines.length
      ? data.lines.map((line) => ({
          key: nextLineKey++,
          id: line.id,
          articleId: line.articleId ?? '',
          amount: line.amount ?? '',
        }))
      : []
  } catch (e) {
    if (requestId === formRequestId) {
      formError.value = e.message
    }
  } finally {
    if (requestId === formRequestId) {
      formLoading.value = false
    }
  }
}

function closeForm() {
  formRequestId += 1
  showForm.value = false
  editingId.value = null
  editingNumber.value = ''
  formError.value = ''
  formLoading.value = false
  form.lines = []
  form.createdBy = ''
  form.updatedBy = ''
  formOptions.value = { articles: [], subdivisions: [] }
}

async function save() {
  if (formLoading.value) return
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
    const month = saved.operationDate.slice(0, 7)
    setGlobalPeriod({ from: month, to: month })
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
      `Удалить документ ${input.documentNumber} от ${formatDate(input.operationDate)} для «${input.subdivisionName}»? Записи регистра также будут удалены.`,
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
</script>

<template>
  <div>
    <PageHeader title="Доходы и расходы">
      <template #actions>
        <button
          class="icon-button page-action primary"
          type="button"
          :title="`Создать ввод ${documentTypeName(activeDocumentSection.typeId)}`"
          :aria-label="`Создать ввод ${documentTypeName(activeDocumentSection.typeId)}`"
          :disabled="loading"
          @click="openCreate(activeDocumentSection.typeId)"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>

    <p v-if="error" class="error">{{ error }}</p>

    <FilterPanel
      :summary="filterSummary"
      :table-id="`income-expenses-${activeDocumentSection.typeId}`"
    >
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="income-expenses-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
        <div class="form-field">
          <label for="record-subdivision-filter">Подразделение</label>
          <AppSelect
            id="record-subdivision-filter"
            v-model="selectedSubdivisionId"
            :options="subdivisionFilterOptions"
            empty-label="Все подразделения"
            aria-label="Фильтр по подразделению"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <Teleport to="body">
      <div
        v-if="showForm"
        class="record-modal-backdrop"
        @click.self="!saving && closeForm()"
      >
        <div
          v-resize-persist="'income-expenses-document-editor'"
          class="record-modal card resizable-modal"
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
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <p v-if="formError" class="error">{{ formError }}</p>
      <p v-if="formLoading" class="muted">Загрузка документа…</p>
      <p v-if="!formLoading && !articleSelectOptions.length" class="error">
        Сначала создайте хотя бы одну статью для ввода {{ documentTypeName(form.typeId) }}.
      </p>
      <p v-if="!formLoading && !subdivisionSelectOptions.length" class="error">
        Сначала создайте хотя бы одно подразделение.
      </p>
      <form v-if="!formLoading" @submit.prevent="save">
        <DocumentEditorTabs
          :document-id="editingId"
          :created-by="form.createdBy"
          :updated-by="form.updatedBy"
        >
        <div class="input-header-grid">
          <div class="form-field">
            <label for="input-date">Дата операций</label>
            <input id="input-date" v-model="form.operationDate" type="date" required />
          </div>
          <div class="form-field">
            <label for="input-subdivision">Подразделение</label>
            <AppSelect
              id="input-subdivision"
              v-model="form.subdivisionId"
              :options="subdivisionSelectOptions"
              placeholder="Выберите подразделение"
              aria-label="Подразделение"
            />
          </div>
        </div>

        <div class="lines-toolbar">
          <h3>Строки ввода</h3>
          <button
            class="icon-button"
            type="button"
            title="Добавить строку"
            aria-label="Добавить строку"
            :disabled="!articleSelectOptions.length || form.lines.length >= 100"
            @click="addLine"
          >
            <i class="fi fi-rr-add" aria-hidden="true"></i>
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
                  <AppSelect
                    v-model="line.articleId"
                    :options="articleSelectOptions"
                    placeholder="Выберите статью"
                    :aria-label="`Статья в строке ${index + 1}`"
                  />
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
                    <i class="fi fi-rr-trash" aria-hidden="true"></i>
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
              :disabled="saving || !articleSelectOptions.length || !subdivisionSelectOptions.length"
            >
              {{ saving ? 'Сохранение…' : 'Ок' }}
            </button>
            <button type="button" :disabled="saving" @click="closeForm">Отмена</button>
          </div>
        </div>
        </DocumentEditorTabs>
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
        @click="selectDocumentType(section.typeId)"
      >
        <span>{{ section.title }}</span>
        <span class="tab-count">{{ section.count }}</span>
      </button>
    </div>

    <section
      :id="`document-panel-${activeDocumentSection.typeId}`"
      class="card table-card document-section"
      role="tabpanel"
      :aria-labelledby="`document-tab-${activeDocumentSection.typeId}`"
    >
      <div class="document-section-header">
        <h2>{{ activeDocumentSection.title }}</h2>
      </div>

      <DataTableTools
        :table-id="`income-expenses-${activeDocumentSection.typeId}`"
        :export-name="`Ввод: ${documentTypeName(activeDocumentSection.typeId)}`"
      />

      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="activeDocumentSection.items.length">
        <thead>
          <tr>
            <th>
              <SortableTableHeader
                field="Number"
                label="Номер"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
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
                field="Subdivision"
                label="Подразделение"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>Строк</th>
            <th>Сумма</th>
            <th style="width: 110px">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="input in activeDocumentSection.items"
            :key="input.id"
            class="editable-row"
            @dblclick="openEdit(input)"
          >
            <td class="nowrap">{{ input.documentNumber }}</td>
            <td class="nowrap">{{ formatDate(input.operationDate) }}</td>
            <td>{{ input.subdivisionName }}</td>
            <td>{{ input.lineCount }}</td>
            <td :class="activeDocumentSection.totalClass">{{ formatAmount(input.total) }}</td>
            <td>
              <div class="actions" @dblclick.stop>
                <button
                  class="icon-button"
                  type="button"
                  title="Редактировать ввод"
                  aria-label="Редактировать ввод"
                  @click="openEdit(input)"
                >
                  <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить ввод"
                  aria-label="Удалить ввод"
                  @click="remove(input)"
                >
                  <i class="fi fi-rr-trash" aria-hidden="true"></i>
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">{{ activeDocumentSection.emptyMessage }}</p>
      <TablePagination
        :pagination="pagination"
        :disabled="loading"
        @change="changePage"
      />
    </section>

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
