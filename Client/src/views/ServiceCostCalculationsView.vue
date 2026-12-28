<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import { serviceCostCalculationsApi } from '../api/serviceCostCalculations'
import { uiWorkspacesApi } from '../api/uiWorkspaces'

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const quantityFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 4,
})

function localDateString(date = new Date()) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function currentMonth() {
  return localDateString().slice(0, 7)
}

function monthParts() {
  const [year, month] = selectedMonth.value.split('-').map(Number)
  return { year, month }
}

function formatPeriod(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function formatQuantity(value) {
  return quantityFormatter.format(Number(value) || 0)
}

function statusClass(name) {
  if (name === 'В обработке') return 'status-progress'
  if (name === 'Обработан') return 'status-processed'
  return 'status-new'
}

const selectedMonth = ref(currentMonth())
const calculationDocument = ref(null)
const loading = ref(false)
const error = ref('')

const showForm = ref(false)
const editingId = ref(null)
const editingNumber = ref('')
const formLoading = ref(false)
const forming = ref(false)
const formError = ref('')
const form = reactive({
  periodMonth: '',
  createdBy: '',
  updatedBy: '',
  lines: [],
  totalQuantity: 0,
  statusName: '',
})
let formRequestId = 0
let processingPollTimer = null

const createActionTitle = computed(() =>
  calculationDocument.value
    ? 'Документ за выбранный месяц уже создан'
    : 'Сформировать расчёт стоимости услуг',
)
const documentIsProcessing = computed(
  () => calculationDocument.value?.statusName === 'В обработке',
)
const formIsProcessing = computed(() => form.statusName === 'В обработке')
const processActionTitle = computed(() =>
  documentIsProcessing.value
    ? 'Обработка уже запущена'
    : 'Запустить обработку',
)
async function initialize() {
  loading.value = true
  error.value = ''
  try {
    await loadWorkspace()
    scheduleProcessingPolling()
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadWorkspace() {
  const { year, month } = monthParts()
  const workspace = await uiWorkspacesApi.getServiceCostCalculations(year, month)
  calculationDocument.value = workspace.document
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
  scheduleProcessingPolling()
}

function openCreate() {
  if (calculationDocument.value) return
  return openForm(null, `${selectedMonth.value}-01`)
}

function openEdit(document) {
  return openForm(document.id)
}

async function openForm(documentId, periodMonth = null) {
  const requestId = ++formRequestId
  editingId.value = documentId
  editingNumber.value = ''
  form.statusName = ''
  formError.value = ''
  formLoading.value = true
  showForm.value = true
  try {
    const data = await uiWorkspacesApi.getServiceCostCalculationForm(documentId, periodMonth)
    if (requestId !== formRequestId) return
    editingId.value = data.id
    editingNumber.value = data.documentNumber || ''
    form.periodMonth = data.periodMonth.slice(0, 7)
    form.createdBy = data.createdBy ?? ''
    form.updatedBy = data.updatedBy ?? ''
    form.lines = data.lines
    form.totalQuantity = Number(data.totalQuantity) || 0
    form.statusName = data.statusName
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
  form.createdBy = ''
  form.updatedBy = ''
  form.lines = []
  form.totalQuantity = 0
  form.statusName = ''
  formError.value = ''
  formLoading.value = false
}

async function save() {
  if (formLoading.value) return
  if (!form.periodMonth) {
    formError.value = 'Укажите календарный месяц.'
    return
  }

  forming.value = true
  formError.value = ''
  const payload = { periodMonth: `${form.periodMonth}-01` }
  try {
    const saved =
      editingId.value === null
        ? await serviceCostCalculationsApi.create(payload)
        : await serviceCostCalculationsApi.update(editingId.value, payload)
    selectedMonth.value = saved.periodMonth.slice(0, 7)
    closeForm()
    await reloadWorkspace()
  } catch (e) {
    formError.value = e.message
  } finally {
    forming.value = false
  }
}

async function remove(document) {
  if (!confirm(`Удалить документ расчёта ${document.documentNumber}?`)) return

  error.value = ''
  try {
    await serviceCostCalculationsApi.remove(document.id)
    await reloadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

async function startProcessing(documentId) {
  error.value = ''
  if (showForm.value) formError.value = ''
  try {
    const result = await serviceCostCalculationsApi.startProcessing(documentId)
    if (showForm.value && String(editingId.value) === String(documentId)) {
      form.statusName = result.statusName
    }
    await reloadWorkspace()
  } catch (e) {
    if (showForm.value) formError.value = e.message
    else error.value = e.message
    await reloadWorkspace()
  }
}

function stopProcessingPolling() {
  if (processingPollTimer !== null) {
    clearTimeout(processingPollTimer)
    processingPollTimer = null
  }
}

function scheduleProcessingPolling() {
  stopProcessingPolling()
  if (!documentIsProcessing.value) return
  processingPollTimer = setTimeout(refreshProcessingState, 2000)
}

async function refreshProcessingState() {
  processingPollTimer = null
  try {
    await loadWorkspace()
    if (showForm.value && editingId.value !== null) {
      const data = await uiWorkspacesApi.getServiceCostCalculationForm(editingId.value)
      if (data) {
        form.statusName = data.statusName
        form.lines = data.lines
        form.totalQuantity = Number(data.totalQuantity) || 0
      }
    }
  } catch (e) {
    error.value = e.message
  }
  scheduleProcessingPolling()
}

onMounted(initialize)
onBeforeUnmount(stopProcessingPolling)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Расчёт стоимости услуг</h1>
      <button
        class="icon-button page-action primary"
        type="button"
        :title="createActionTitle"
        :aria-label="createActionTitle"
        :disabled="loading || Boolean(calculationDocument)"
        @click="openCreate"
      >
        <i class="fi fi-rr-add" aria-hidden="true"></i>
      </button>
    </div>

    <p class="muted page-note">
      Документ формируется один раз за календарный месяц и фиксирует снимок итоговых количеств оказанных услуг за этот месяц.
    </p>
    <p class="muted stub-note">
      Денежный расчёт стоимости будет добавлен после определения тарифов и методики распределения.
    </p>
    <p v-if="error" class="error">{{ error }}</p>

    <div class="period-controls card">
      <div class="form-field">
        <label for="cost-calculation-month">Календарный месяц</label>
        <input
          id="cost-calculation-month"
          v-model="selectedMonth"
          type="month"
          required
          @change="reloadWorkspace"
        />
      </div>
    </div>

    <div class="card table-card">
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="calculationDocument">
        <thead>
          <tr>
            <th>Документ</th>
            <th>Месяц</th>
            <th>Статус</th>
            <th>Строк расчёта</th>
            <th>Итого количества</th>
            <th class="action-column">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr class="editable-row" @dblclick="openEdit(calculationDocument)">
            <td class="nowrap">{{ calculationDocument.documentNumber }}</td>
            <td class="nowrap period-cell">
              {{ formatPeriod(calculationDocument.periodMonth) }}
            </td>
            <td>
              <span
                class="status-badge"
                :class="statusClass(calculationDocument.statusName)"
              >
                {{ calculationDocument.statusName }}
              </span>
            </td>
            <td class="count-cell">{{ calculationDocument.lineCount }}</td>
            <td class="quantity-cell">
              {{ formatQuantity(calculationDocument.totalQuantity) }}
            </td>
            <td>
              <div class="actions" @dblclick.stop>
                <button
                  class="icon-button primary"
                  type="button"
                  :title="processActionTitle"
                  :aria-label="processActionTitle"
                  :disabled="documentIsProcessing"
                  @click="startProcessing(calculationDocument.id)"
                >
                  <i class="fi fi-rr-play" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button"
                  type="button"
                  title="Открыть документ"
                  aria-label="Открыть документ"
                  @click="openEdit(calculationDocument)"
                >
                  <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить документ"
                  aria-label="Удалить документ"
                  @click="remove(calculationDocument)"
                >
                  <i class="fi fi-rr-trash" aria-hidden="true"></i>
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">За выбранный месяц документ не сформирован.</p>
    </div>

    <Teleport to="body">
      <div
        v-if="showForm"
        class="document-modal-backdrop"
        @click.self="!forming && closeForm()"
      >
        <div
          v-resize-persist="'service-cost-calculation-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="service-cost-calculation-title"
        >
          <div class="modal-header">
            <div class="modal-title-group">
              <h2 id="service-cost-calculation-title" class="modal-title">
                {{ editingId === null ? 'Новый расчёт' : `Документ ${editingNumber}` }}
              </h2>
              <span
                v-if="form.statusName"
                class="status-badge"
                :class="statusClass(form.statusName)"
              >
                {{ form.statusName }}
              </span>
            </div>
            <div class="modal-header-actions">
              <button
                v-if="editingId !== null"
                class="icon-button primary"
                type="button"
                :title="formIsProcessing ? 'Обработка уже запущена' : 'Запустить обработку'"
                :aria-label="formIsProcessing ? 'Обработка уже запущена' : 'Запустить обработку'"
                :disabled="formIsProcessing || formLoading"
                @click="startProcessing(editingId)"
              >
                <i class="fi fi-rr-play" aria-hidden="true"></i>
              </button>
              <button
                class="icon-button modal-close"
                type="button"
                title="Закрыть"
                aria-label="Закрыть"
                :disabled="forming"
                @click="closeForm"
              >
                <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
              </button>
            </div>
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
                  <label for="cost-calculation-form-month">Календарный месяц</label>
                  <input
                    id="cost-calculation-form-month"
                    v-model="form.periodMonth"
                    type="month"
                    required
                  />
                </div>
              </div>

              <div v-if="editingId !== null && form.lines.length" class="lines-wrap">
                <table class="lines-table">
                  <thead>
                    <tr>
                      <th>Источник</th>
                      <th>Услуга</th>
                      <th>Получатель</th>
                      <th class="quantity-column">Количество</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="line in form.lines" :key="line.id">
                      <td>{{ line.sourceSubdivisionName }}</td>
                      <td>{{ line.providedServiceName }}</td>
                      <td>{{ line.recipientSubdivisionName }}</td>
                      <td class="quantity-cell">{{ formatQuantity(line.quantity) }}</td>
                    </tr>
                  </tbody>
                </table>
              </div>
              <p v-else-if="editingId !== null" class="muted calculation-empty">
                За выбранный месяц фактические количества услуг не найдены. Документ сформирован с пустым расчётом.
              </p>
              <p v-else class="muted calculation-empty">
                Строки расчёта будут сформированы после сохранения из документов фактического количества услуг за выбранный месяц.
              </p>

              <div class="form-footer">
                <span v-if="editingId !== null" class="total">
                  Итого количества:
                  <strong>{{ formatQuantity(form.totalQuantity) }}</strong>
                </span>
                <span v-else class="muted form-hint">
                  Повторное создание документа за тот же месяц запрещено.
                </span>
                <div class="actions">
                  <button type="submit" class="primary" :disabled="forming">
                    {{
                      forming
                        ? 'Формирование…'
                        : editingId === null
                          ? 'Сформировать'
                          : 'Пересчитать'
                    }}
                  </button>
                  <button type="button" :disabled="forming" @click="closeForm">Отмена</button>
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
.page-note {
  margin: -8px 0 8px;
  max-width: 860px;
}

.stub-note {
  margin: 0 0 20px;
  max-width: 860px;
  font-size: 0.86rem;
}

.period-controls {
  display: grid;
  grid-template-columns: minmax(220px, 360px);
  margin-bottom: 16px;
}

.period-controls .form-field {
  margin-bottom: 0;
}

.table-card,
.lines-wrap {
  overflow-x: auto;
}

.nowrap,
.count-cell,
.quantity-cell {
  white-space: nowrap;
}

.period-cell {
  text-transform: capitalize;
}

.count-cell {
  font-weight: 600;
  text-align: center;
}

.quantity-cell {
  font-variant-numeric: tabular-nums;
  text-align: right;
}

.status-badge {
  display: inline-flex;
  align-items: center;
  padding: 2px 8px;
  border-radius: 999px;
  font-size: 0.78rem;
  font-weight: 600;
  white-space: nowrap;
}

.status-new {
  background: #eff6ff;
  color: #1d4ed8;
}

.status-progress {
  background: #fef3c7;
  color: #92400e;
}

.status-processed {
  background: #dcfce7;
  color: #166534;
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
  width: min(860px, 100%);
  min-width: min(620px, calc(100vw - 40px));
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header,
.form-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.modal-header {
  margin-bottom: 16px;
}

.modal-header-actions {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.modal-title-group {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.modal-title {
  margin: 0;
  font-size: 1.1rem;
}

.modal-error {
  padding: 8px 10px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
}

.document-fields {
  display: grid;
  grid-template-columns: minmax(220px, 360px);
  margin-bottom: 14px;
}

.document-fields .form-field {
  margin-bottom: 0;
}

.document-fields input {
  height: 34px;
  padding-top: 5px;
  padding-bottom: 5px;
}

.lines-wrap {
  border: 1px solid var(--border);
  border-radius: 8px;
}

.lines-table th,
.lines-table td {
  padding: 7px 9px;
}

.lines-table th {
  background: #f8fafc;
}

.lines-table tbody tr:last-child td {
  border-bottom: 0;
}

.quantity-column {
  width: 140px;
}

.calculation-empty {
  margin: 0;
  padding: 14px;
  border: 1px dashed #cbd5e1;
  border-radius: 8px;
  background: #f8fafc;
  font-size: 0.87rem;
}

.form-footer {
  margin-top: 16px;
}

.total {
  color: var(--muted);
  font-size: 0.86rem;
}

.total strong {
  color: var(--text);
  font-variant-numeric: tabular-nums;
}

.form-hint {
  max-width: 430px;
  font-size: 0.82rem;
}

@media (max-width: 620px) {
  .document-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .form-footer {
    align-items: flex-start;
    flex-direction: column;
  }

  .document-fields {
    grid-template-columns: 1fr;
  }

  .form-footer .actions {
    align-self: flex-end;
  }
}
</style>
