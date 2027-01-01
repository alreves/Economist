<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import SearchableSubdivisionSelect from '../components/SearchableSubdivisionSelect.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { serviceProvisionApi } from '../api/serviceProvision'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { useServerPagination } from '../composables/useServerPagination'
import {
  formatPeriodSummary,
  periodQuery,
} from '../utils/period'
import {
  acceptWorkspacePeriod,
  hasGlobalPeriod,
  setGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
let nextRecipientKey = 1

const documents = ref([])
const formOptions = ref({
  subdivisions: [],
  distributionMethods: [],
  recentSubdivisionIds: [],
})
const loading = ref(false)
const error = ref('')
const saving = ref(false)
const formError = ref('')
const formLoading = ref(false)
const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const showForm = ref(false)
const editingId = ref(null)
const editingNumber = ref('')
const form = reactive({
  periodMonth: '',
  executorId: '',
  distributionMethodId: '',
  createdBy: '',
  updatedBy: '',
  recipients: [],
})
let formRequestId = 0

const distributionMethodOptions = computed(() =>
  formOptions.value.distributionMethods.map((item) => ({
    value: item.id,
    label: item.name,
  })),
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
  const workspace = await uiWorkspacesApi.getServiceProvision(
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

function formatPeriod(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function recipientNames(document) {
  return document.recipientNames.join(', ')
}

function preferredSubdivisionId(excludeId = null) {
  for (const subdivisionId of formOptions.value.recentSubdivisionIds) {
    if (subdivisionId === Number(excludeId)) continue
    if (formOptions.value.subdivisions.some((item) => item.id === subdivisionId)) {
      return subdivisionId
    }
  }

  return formOptions.value.subdivisions.find((item) => item.id !== Number(excludeId))?.id ?? ''
}

function createRecipientRow(subdivisionId = null) {
  const executorId = Number(form.executorId)
  return {
    key: nextRecipientKey++,
    subdivisionId: subdivisionId ?? preferredSubdivisionId(executorId),
  }
}

function openCreate() {
  return openForm(null, `${selectedPeriod.value.from}-01`)
}

function openEdit(document) {
  return openForm(document.id)
}

async function openForm(documentId, periodMonth = null) {
  const requestId = ++formRequestId
  editingId.value = documentId
  editingNumber.value = ''
  formError.value = ''
  formLoading.value = true
  showForm.value = true

  try {
    const data = await uiWorkspacesApi.getServiceProvisionForm(documentId, periodMonth)
    if (requestId !== formRequestId) return
    formOptions.value = {
      subdivisions: data.subdivisions,
      distributionMethods: data.distributionMethods,
      recentSubdivisionIds: data.recentSubdivisionIds,
    }
    editingId.value = data.id
    editingNumber.value = data.documentNumber || ''
    form.periodMonth = data.periodMonth.slice(0, 7)
    form.executorId = data.executorSubdivisionId ?? ''
    form.distributionMethodId = data.distributionMethodId ?? ''
    form.createdBy = data.createdBy ?? ''
    form.updatedBy = data.updatedBy ?? ''
    form.recipients = data.recipients.map((item) => ({
      key: nextRecipientKey++,
      subdivisionId: item.subdivisionId,
    }))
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
  form.distributionMethodId = ''
  form.recipients = []
  formError.value = ''
  formLoading.value = false
  formOptions.value = {
    subdivisions: [],
    distributionMethods: [],
    recentSubdivisionIds: [],
  }
}

function onExecutorChange() {
  const executorId = Number(form.executorId)
  const fallback = preferredSubdivisionId(executorId)
  for (const row of form.recipients) {
    if (Number(row.subdivisionId) === executorId) {
      row.subdivisionId = fallback
    }
  }
}

function addRecipient() {
  form.recipients.push(createRecipientRow())
}

function removeRecipient(index) {
  if (form.recipients.length > 1) {
    form.recipients.splice(index, 1)
  }
}

async function save() {
  if (formLoading.value) return
  if (
    !form.periodMonth
    || !form.executorId
    || !form.distributionMethodId
    || !form.recipients.length
  ) {
    formError.value =
      'Укажите месяц, исполнителя, способ распределения и хотя бы одного получателя.'
    return
  }

  const recipientIds = form.recipients.map((row) => Number(row.subdivisionId))
  if (recipientIds.some((id) => !Number.isInteger(id) || id <= 0)) {
    formError.value = 'Выберите подразделение в каждой строке.'
    return
  }

  if (new Set(recipientIds).size !== recipientIds.length) {
    formError.value = 'Подразделения-получатели не должны повторяться.'
    return
  }

  saving.value = true
  formError.value = ''
  const payload = {
    periodMonth: `${form.periodMonth}-01`,
    executorSubdivisionId: Number(form.executorId),
    distributionMethodId: Number(form.distributionMethodId),
    recipientSubdivisionIds: recipientIds,
  }

  try {
    const saved =
      editingId.value === null
        ? await serviceProvisionApi.create(payload)
        : await serviceProvisionApi.update(editingId.value, payload)
    const month = saved.periodMonth.slice(0, 7)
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
  const label = `${document.documentNumber}, ${document.executorSubdivisionName}, ${formatPeriod(document.periodMonth)}`
  if (!confirm(`Удалить документ оказания услуг подразделениям: ${label}?`)) return

  error.value = ''
  try {
    await serviceProvisionApi.remove(document.id)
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
      title="Оказание услуг подразделениям"
      description="Документ фиксирует, что одно подразделение в течение месяца оказывало услуги другим подразделениям."
    >
      <template #actions>
        <button
          class="icon-button page-action primary"
          type="button"
          title="Создать документ оказания услуг подразделениям"
          aria-label="Создать документ оказания услуг подразделениям"
          :disabled="loading"
          @click="openCreate"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>
    <p v-if="error" class="error">{{ error }}</p>

    <FilterPanel :summary="filterSummary" table-id="service-provision">
      <div class="period-controls">
        <div class="form-field">
          <label>Период</label>
          <PeriodRangePicker
            id-prefix="service-provision-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <div class="card table-card">
      <DataTableTools
        table-id="service-provision"
        export-name="Оказание услуг подразделениям"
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
                label="Месяц"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>
              <SortableTableHeader
                field="Subdivision"
                label="Исполнитель"
                :sort-by="sortBy"
                :sort-direction="sortDirection"
                @sort="changeSort"
              />
            </th>
            <th>Способ распределения</th>
            <th>Получателей</th>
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
            <td class="nowrap period-cell">{{ formatPeriod(document.periodMonth) }}</td>
            <td>{{ document.executorSubdivisionName }}</td>
            <td>{{ document.distributionMethodName }}</td>
            <td class="count-cell" :title="recipientNames(document)">
              {{ document.recipientCount }}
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
          v-resize-persist="'subdivision-service-provision-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="service-provision-document-title"
        >
          <div class="modal-header">
            <h2 id="service-provision-document-title" class="modal-title">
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
          <form v-if="!formLoading" @submit.prevent="save">
            <p v-if="formError" class="error modal-error">{{ formError }}</p>

            <DocumentEditorTabs
              :document-id="editingId"
              :created-by="form.createdBy"
              :updated-by="form.updatedBy"
            >

            <div class="document-fields">
              <div class="form-field">
                <label for="service-provision-document-month">Месяц</label>
                <input
                  id="service-provision-document-month"
                  v-model="form.periodMonth"
                  type="month"
                  required
                />
              </div>
              <div class="form-field">
                <label for="service-provision-document-executor">Подразделение-исполнитель</label>
                <SearchableSubdivisionSelect
                  id="service-provision-document-executor"
                  v-model.number="form.executorId"
                  :subdivisions="formOptions.subdivisions"
                  :recent-ids="formOptions.recentSubdivisionIds"
                  placeholder="Найдите подразделение по названию"
                  aria-label="Подразделение-исполнитель"
                  @change="onExecutorChange"
                />
              </div>
              <div class="form-field">
                <label for="service-provision-document-distribution-method">Способ распределения</label>
                <AppSelect
                  id="service-provision-document-distribution-method"
                  v-model="form.distributionMethodId"
                  :options="distributionMethodOptions"
                  placeholder="Выберите способ распределения"
                  aria-label="Способ распределения"
                />
              </div>
            </div>

            <div class="recipients-header">
              <div>
                <h3>Подразделения-получатели</h3>
                <p class="muted recipients-note">
                  Добавьте по строке для каждого подразделения.
                </p>
              </div>
              <button
                class="icon-button"
                type="button"
                title="Добавить строку"
                aria-label="Добавить строку"
                :disabled="form.recipients.length >= 100"
                @click="addRecipient"
              >
                <i class="fi fi-rr-add" aria-hidden="true"></i>
              </button>
            </div>

            <div class="recipient-lines-wrap">
              <table class="recipient-lines-table">
                <thead>
                  <tr>
                    <th>Подразделение</th>
                    <th class="line-action-column" />
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(row, index) in form.recipients" :key="row.key">
                    <td>
                      <SearchableSubdivisionSelect
                        v-model="row.subdivisionId"
                        :subdivisions="formOptions.subdivisions"
                        :recent-ids="formOptions.recentSubdivisionIds"
                        :disabled-ids="[Number(form.executorId)]"
                        placeholder="Найдите подразделение по названию"
                        :aria-label="`Подразделение в строке ${index + 1}`"
                      />
                    </td>
                    <td class="line-action-cell">
                      <button
                        class="icon-button danger"
                        type="button"
                        title="Удалить строку"
                        aria-label="Удалить строку"
                        :disabled="form.recipients.length === 1"
                        @click="removeRecipient(index)"
                      >
                        <i class="fi fi-rr-trash" aria-hidden="true"></i>
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="form-footer">
              <span class="muted">Суммы и описание услуги в документ пока не включаются.</span>
              <div class="actions">
                <button type="submit" class="primary" :disabled="saving">
                  {{ saving ? 'Сохранение…' : 'Сохранить' }}
                </button>
                <button type="button" :disabled="saving" @click="closeForm">
                  Отмена
                </button>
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

.period-cell {
  text-transform: capitalize;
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
  width: min(720px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header,
.recipients-header,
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
  grid-template-columns: minmax(0, 0.8fr) minmax(0, 1.1fr) minmax(0, 1.1fr);
  gap: 12px;
  margin-bottom: 14px;
}

.document-fields .form-field {
  min-width: 0;
  margin-bottom: 0;
}

.document-fields input {
  height: 34px;
  padding-top: 5px;
  padding-bottom: 5px;
}

.recipients-header {
  align-items: flex-end;
  margin: 2px 0 10px;
}

.recipients-header h3 {
  margin: 0 0 2px;
  font-size: 0.95rem;
}

.recipients-note {
  margin: 0;
  font-size: 0.82rem;
}

.recipient-lines-wrap {
  border: 1px solid var(--border);
  border-radius: 8px;
}

.recipient-lines-table {
  table-layout: fixed;
}

.recipient-lines-table th,
.recipient-lines-table td {
  padding: 6px 8px;
}

.recipient-lines-table th {
  background: #f8fafc;
}

.recipient-lines-table tbody tr:last-child td {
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
  max-width: 360px;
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
