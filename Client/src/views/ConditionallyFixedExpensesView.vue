<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { conditionallyFixedExpensesApi } from '../api/conditionallyFixedExpenses'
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

const documents = ref([])
const formOptions = ref({
  articles: [],
  characteristics: [],
  subdivisions: [],
})
const loading = ref(false)
const error = ref('')
const formError = ref('')
const formLoading = ref(false)
const saving = ref(false)
const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const showForm = ref(false)
const editingId = ref(null)
const editingNumber = ref('')
const form = reactive({
  operationDate: '',
  articleId: '',
  characteristicId: '',
  totalAmount: '',
  createdBy: '',
  updatedBy: '',
  lines: [],
})
let formRequestId = 0

const articleOptions = computed(() =>
  formOptions.value.articles.map((item) => ({ value: item.id, label: item.name })),
)
const characteristicOptions = computed(() =>
  formOptions.value.characteristics.map((item) => ({
    value: item.id,
    label: `${item.name}${item.unit ? ` (${item.unit})` : ''}`,
  })),
)
const subdivisionOptions = computed(() =>
  formOptions.value.subdivisions.map((item) => ({ value: item.id, label: item.name })),
)
const filterSummary = computed(() => [formatPeriodSummary(selectedPeriod.value)])

async function initialize() {
  loading.value = true
  error.value = ''

  try {
    await loadWorkspace(true)
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadWorkspace(resolveLatest = false) {
  const hadPeriod = hasGlobalPeriod()
  const { from, to } = periodQuery(selectedPeriod.value)
  const workspace = await uiWorkspacesApi.getConditionallyFixedExpenses(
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
  documents.value = workspace.documents
}

async function reloadWorkspace() {
  loading.value = true
  error.value = ''
  try {
    await loadWorkspace()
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
  return reloadWorkspace()
}

function reloadFromFirstPage() {
  resetPagination()
  return reloadWorkspace()
}

function changePage(page) {
  pagination.page = page
  return reloadWorkspace()
}

function formatDate(value) {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('ru-RU')
}

function formatAmount(value) {
  return amountFormatter.format(Number(value))
}

function characteristicLabel(item) {
  return `${item.name}${item.unit ? ` (${item.unit})` : ''}`
}

function documentSubdivisionNames(document) {
  return document.subdivisionNames.join(', ')
}

function createLine(subdivisionId = null) {
  return {
    key: nextLineKey++,
    subdivisionId: subdivisionId ?? formOptions.value.subdivisions[0]?.id ?? '',
  }
}

function openCreate() {
  const today = localDateString()
  const operationDate = today.startsWith(selectedPeriod.value.from)
    ? today
    : `${selectedPeriod.value.from}-01`
  return openForm(null, operationDate)
}

function openEdit(document) {
  return openForm(document.id)
}

async function openForm(documentId, operationDate = null) {
  const requestId = ++formRequestId
  editingId.value = documentId
  editingNumber.value = ''
  formError.value = ''
  formLoading.value = true
  showForm.value = true

  try {
    const data = await uiWorkspacesApi.getConditionallyFixedExpenseForm(
      documentId,
      operationDate,
    )
    if (requestId !== formRequestId) return
    formOptions.value = {
      articles: data.articles,
      characteristics: data.characteristics,
      subdivisions: data.subdivisions,
    }
    editingId.value = data.id
    editingNumber.value = data.documentNumber || ''
    form.operationDate = data.operationDate
    form.articleId = data.articleId ?? ''
    form.characteristicId = data.characteristicId ?? ''
    form.totalAmount = data.totalAmount ?? ''
    form.createdBy = data.createdBy ?? ''
    form.updatedBy = data.updatedBy ?? ''
    form.lines = data.lines.length
      ? data.lines.map((item) => createLine(item.subdivisionId))
      : [createLine()]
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
  form.lines = []
  form.createdBy = ''
  form.updatedBy = ''
  formError.value = ''
  formLoading.value = false
  formOptions.value = { articles: [], characteristics: [], subdivisions: [] }
}

function addLine() {
  form.lines.push(createLine())
}

function removeLine(index) {
  if (form.lines.length > 1) {
    form.lines.splice(index, 1)
  }
}

async function save() {
  if (formLoading.value) return
  const subdivisionIds = form.lines.map((line) => Number(line.subdivisionId))
  const amount = Number(form.totalAmount)
  if (
    !form.operationDate
    || !form.articleId
    || !form.characteristicId
    || !Number.isFinite(amount)
    || amount <= 0
    || subdivisionIds.some((id) => !Number.isInteger(id) || id <= 0)
  ) {
    formError.value = 'Заполните дату, статью, характеристику, сумму и все строки.'
    return
  }

  if (new Set(subdivisionIds).size !== subdivisionIds.length) {
    formError.value = 'Подразделения не должны повторяться.'
    return
  }

  saving.value = true
  formError.value = ''
  const payload = {
    operationDate: form.operationDate,
    articleId: Number(form.articleId),
    characteristicId: Number(form.characteristicId),
    totalAmount: amount,
    subdivisionIds,
  }

  try {
    const saved =
      editingId.value === null
        ? await conditionallyFixedExpensesApi.create(payload)
        : await conditionallyFixedExpensesApi.update(editingId.value, payload)
    const month = saved.operationDate.slice(0, 7)
    setGlobalPeriod({ from: month, to: month })
    closeForm()
    await reloadWorkspace()
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(document) {
  const label = `${document.documentNumber}, ${formatDate(document.operationDate)}, ${document.articleName}`
  if (!confirm(`Удалить условно-постоянный расход: ${label}? Записи регистра также будут удалены.`)) return

  error.value = ''
  try {
    await conditionallyFixedExpensesApi.remove(document.id)
    await reloadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <PageHeader
      title="Условно-постоянные расходы"
      description="Сумма распределяется пропорционально последнему значению выбранной характеристики на дату документа и записывается в регистр расходов."
    >
      <template #actions>
        <button
          class="icon-button page-action primary"
          type="button"
          title="Создать документ условно-постоянных расходов"
          aria-label="Создать документ условно-постоянных расходов"
          :disabled="loading"
          @click="openCreate"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>
    <p v-if="error" class="error">{{ error }}</p>
    <FilterPanel
      :summary="filterSummary"
      table-id="conditionally-fixed-expenses"
    >
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="fixed-expense-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <div class="card table-card">
      <DataTableTools
        table-id="conditionally-fixed-expenses"
        export-name="Условно-постоянные расходы"
      />
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="documents.length">
        <thead>
          <tr>
            <th>
              <SortableTableHeader
                field="Number"
                label="Документ"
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
            <th>Статья</th>
            <th>База распределения</th>
            <th>Сумма</th>
            <th>Подразделений</th>
            <th class="action-column">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="document in documents"
            :key="document.id"
            class="editable-row"
            @dblclick="openEdit(document)"
          >
            <td class="nowrap">{{ document.documentNumber }}</td>
            <td class="nowrap">{{ formatDate(document.operationDate) }}</td>
            <td>{{ document.articleName }}</td>
            <td>{{ characteristicLabel({ name: document.characteristicName, unit: document.characteristicUnit }) }}</td>
            <td class="amount-cell">{{ formatAmount(document.totalAmount) }}</td>
            <td class="count-cell" :title="documentSubdivisionNames(document)">
              {{ document.subdivisionCount }}
            </td>
            <td>
              <div class="actions" @dblclick.stop>
                <button
                  class="icon-button"
                  type="button"
                  title="Редактировать документ"
                  aria-label="Редактировать документ"
                  @click="openEdit(document)"
                >
                  <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить документ"
                  aria-label="Удалить документ"
                  @click="remove(document)"
                >
                  <i class="fi fi-rr-trash" aria-hidden="true"></i>
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">За выбранный период документов нет.</p>
      <TablePagination
        :pagination="pagination"
        :disabled="loading"
        @change="changePage"
      />
    </div>

    <Teleport to="body">
      <div
        v-if="showForm"
        class="document-modal-backdrop"
        @click.self="!saving && closeForm()"
      >
        <div
          v-resize-persist="'conditionally-fixed-expense-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="fixed-expense-document-title"
        >
          <div class="modal-header">
            <h2 id="fixed-expense-document-title" class="modal-title">
              {{ editingId === null ? 'Новый документ' : `Документ ${editingNumber}` }}
            </h2>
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

          <p v-if="formLoading" class="muted">Загрузка документа…</p>
          <form v-else @submit.prevent="save">
            <p v-if="formError" class="error modal-error">{{ formError }}</p>

            <DocumentEditorTabs
              :document-id="editingId"
              :created-by="form.createdBy"
              :updated-by="form.updatedBy"
            >

            <div class="document-fields">
              <div class="form-field">
                <label for="fixed-expense-date">Дата операции</label>
                <input id="fixed-expense-date" v-model="form.operationDate" type="date" required />
              </div>
              <div class="form-field">
                <label for="fixed-expense-article">Статья расходов</label>
                <AppSelect
                  id="fixed-expense-article"
                  v-model="form.articleId"
                  :options="articleOptions"
                  placeholder="Выберите статью"
                  aria-label="Статья расходов"
                />
              </div>
              <div class="form-field">
                <label for="fixed-expense-characteristic">Характеристика для распределения</label>
                <AppSelect
                  id="fixed-expense-characteristic"
                  v-model="form.characteristicId"
                  :options="characteristicOptions"
                  placeholder="Выберите характеристику"
                  aria-label="Характеристика для распределения"
                />
              </div>
              <div class="form-field">
                <label for="fixed-expense-total">Общая сумма, ₽</label>
                <input
                  id="fixed-expense-total"
                  v-model="form.totalAmount"
                  type="number"
                  min="0.01"
                  max="999999999999.99"
                  step="0.01"
                  required
                />
              </div>
            </div>

            <div class="lines-header">
              <div>
                <h3>Подразделения</h3>
                <p class="muted lines-note">Доля рассчитывается автоматически при сохранении.</p>
              </div>
              <button
                class="icon-button"
                type="button"
                title="Добавить подразделение"
                aria-label="Добавить подразделение"
                :disabled="form.lines.length >= 100"
                @click="addLine"
              >
                <i class="fi fi-rr-add" aria-hidden="true"></i>
              </button>
            </div>

            <div class="lines-wrap">
              <table class="lines-table">
                <thead>
                  <tr>
                    <th>Подразделение</th>
                    <th class="line-action-column" />
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(line, index) in form.lines" :key="line.key">
                    <td>
                      <AppSelect
                        v-model="line.subdivisionId"
                        :options="subdivisionOptions"
                        placeholder="Выберите подразделение"
                        :aria-label="`Подразделение в строке ${index + 1}`"
                      />
                    </td>
                    <td class="line-action-cell">
                      <button
                        class="icon-button danger"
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
              <span class="muted">Остаток при округлении распределяется так, чтобы сумма долей точно совпадала с общей суммой.</span>
              <div class="actions">
                <button type="submit" class="primary" :disabled="saving">
                  {{ saving ? 'Сохранение…' : 'Сохранить' }}
                </button>
                <button type="button" :disabled="saving" @click="closeForm">Отмена</button>
              </div>
            </div>
            </DocumentEditorTabs>
          </form>
        </div>
      </div>
    </Teleport>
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

.amount-cell {
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.count-cell {
  width: 120px;
  font-weight: 600;
  text-align: center;
}

.action-column {
  width: 110px;
}

.document-modal-backdrop {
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

.document-modal {
  width: min(780px, 100%);
  max-height: calc(100vh - 40px);
  overflow: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header,
.lines-header,
.form-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.modal-header {
  margin-bottom: 16px;
}

.modal-title {
  margin: 0;
  font-size: 1.1rem;
}

.modal-close {
  font-size: 1.15rem;
}

.modal-error {
  padding: 8px 10px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
}

.document-fields {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0 16px;
}

.lines-header {
  align-items: flex-end;
  margin: 2px 0 10px;
}

.lines-header h3 {
  margin: 0 0 2px;
  font-size: 0.95rem;
}

.lines-note {
  margin: 0;
  font-size: 0.82rem;
}

.lines-wrap {
  border: 1px solid var(--border);
  border-radius: 8px;
}

.lines-table {
  table-layout: fixed;
}

.lines-table th,
.lines-table td {
  padding: 6px 8px;
}

.lines-table th {
  background: #f8fafc;
}

.lines-table tbody tr:last-child td {
  border-bottom: 0;
}

.line-action-column {
  width: 46px;
}

.line-action-cell {
  text-align: right;
}

.form-footer {
  margin-top: 16px;
}

.form-footer > .muted {
  max-width: 390px;
  font-size: 0.82rem;
}

@media (max-width: 700px) {
  .period-controls {
    grid-template-columns: 1fr;
  }

  .document-fields {
    grid-template-columns: 1fr;
  }

  .form-footer {
    align-items: flex-start;
    flex-direction: column;
  }
}

@media (max-width: 620px) {
  .document-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }
}
</style>
