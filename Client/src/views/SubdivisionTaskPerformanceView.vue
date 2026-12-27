<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import SearchableSubdivisionSelect from '../components/SearchableSubdivisionSelect.vue'
import { subdivisionsApi } from '../api/subdivisions'
import { subdivisionTaskPerformanceApi } from '../api/subdivisionTaskPerformance'

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
let nextRecipientKey = 1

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

const documents = ref([])
const subdivisions = ref([])
const recentSubdivisionIds = ref([])
const loading = ref(false)
const error = ref('')
const saving = ref(false)
const formError = ref('')
const selectedMonth = ref(currentMonth())
const showForm = ref(false)
const editingId = ref(null)
const editingNumber = ref('')
const form = reactive({
  periodMonth: '',
  executorId: '',
  recipients: [],
})

const canCreate = computed(() => subdivisions.value.length >= 2)

async function initialize() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    const [subdivisionItems, recentSubdivisions, documentItems] = await Promise.all([
      subdivisionsApi.getAll(),
      subdivisionTaskPerformanceApi.getRecentSubdivisions(5),
      subdivisionTaskPerformanceApi.getByMonth(year, month),
    ])
    subdivisions.value = subdivisionItems.filter((item) => !item.isFolder)
    recentSubdivisionIds.value = recentSubdivisions.map((item) => item.id)
    documents.value = documentItems
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadRecentSubdivisions() {
  const recentSubdivisions = await subdivisionTaskPerformanceApi.getRecentSubdivisions(5)
  recentSubdivisionIds.value = recentSubdivisions.map((item) => item.id)
}

async function loadDocuments() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    documents.value = await subdivisionTaskPerformanceApi.getByMonth(year, month)
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

function formatPeriod(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function recipientNames(document) {
  return document.recipients.map((item) => item.subdivisionName).join(', ')
}

function preferredSubdivisionId(excludeId = null) {
  for (const subdivisionId of recentSubdivisionIds.value) {
    if (subdivisionId === Number(excludeId)) continue
    if (subdivisions.value.some((item) => item.id === subdivisionId)) {
      return subdivisionId
    }
  }

  return subdivisions.value.find((item) => item.id !== Number(excludeId))?.id ?? ''
}

function createRecipientRow(subdivisionId = null) {
  const executorId = Number(form.executorId)
  return {
    key: nextRecipientKey++,
    subdivisionId: subdivisionId ?? preferredSubdivisionId(executorId),
  }
}

function openCreate() {
  editingId.value = null
  editingNumber.value = ''
  form.periodMonth = selectedMonth.value
  form.executorId = preferredSubdivisionId()
  form.recipients = [createRecipientRow()]
  formError.value = ''
  showForm.value = true
}

function openEdit(document) {
  editingId.value = document.id
  editingNumber.value = document.documentNumber
  form.periodMonth = document.periodMonth.slice(0, 7)
  form.executorId = document.executorSubdivisionId
  form.recipients = document.recipients.map((item) =>
    createRecipientRow(item.subdivisionId),
  )
  formError.value = ''
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
  editingNumber.value = ''
  form.recipients = []
  formError.value = ''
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
  if (!form.periodMonth || !form.executorId || !form.recipients.length) {
    formError.value = 'Укажите месяц, исполнителя и хотя бы одного получателя.'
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
    recipientSubdivisionIds: recipientIds,
  }

  try {
    const saved =
      editingId.value === null
        ? await subdivisionTaskPerformanceApi.create(payload)
        : await subdivisionTaskPerformanceApi.update(editingId.value, payload)
    selectedMonth.value = saved.periodMonth.slice(0, 7)
    closeForm()
    await Promise.all([loadDocuments(), loadRecentSubdivisions()])
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(document) {
  const label = `${document.documentNumber}, ${document.executorSubdivisionName}, ${formatPeriod(document.periodMonth)}`
  if (!confirm(`Удалить документ выполнения задач: ${label}?`)) return

  error.value = ''
  try {
    await subdivisionTaskPerformanceApi.remove(document.id)
    await Promise.all([loadDocuments(), loadRecentSubdivisions()])
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <div class="page-header">
      <h1>Выполнение задач</h1>
      <button
        class="icon-button page-action primary"
        type="button"
        title="Создать документ выполнения задач"
        aria-label="Создать документ выполнения задач"
        :disabled="!canCreate"
        @click="openCreate"
      >
        ➕
      </button>
    </div>

    <p class="muted page-note">
      Документ фиксирует, что одно подразделение в течение месяца выполняло задачи для других подразделений.
    </p>
    <p v-if="error" class="error">{{ error }}</p>
    <p v-if="!canCreate" class="muted">
      Для создания документа нужны как минимум два подразделения.
    </p>

    <div class="period-controls card">
      <div class="form-field">
        <label for="task-performance-month">Месяц</label>
        <input
          id="task-performance-month"
          v-model="selectedMonth"
          type="month"
          required
          @change="loadDocuments"
        />
      </div>
    </div>

    <div class="card table-card">
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="documents.length">
        <thead>
          <tr>
            <th>Документ</th>
            <th>Месяц</th>
            <th>Исполнитель</th>
            <th>Получателей</th>
            <th>Автор</th>
            <th>Последний редактор</th>
            <th class="action-column">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="document in documents" :key="document.id">
            <td class="nowrap">{{ document.documentNumber }}</td>
            <td class="nowrap period-cell">{{ formatPeriod(document.periodMonth) }}</td>
            <td>{{ document.executorSubdivisionName }}</td>
            <td class="count-cell" :title="recipientNames(document)">
              {{ document.recipients.length }}
            </td>
            <td>{{ document.createdBy || '—' }}</td>
            <td>{{ document.updatedBy || '—' }}</td>
            <td>
              <div class="actions">
                <button
                  class="icon-button"
                  type="button"
                  title="Редактировать документ"
                  aria-label="Редактировать документ"
                  @click="openEdit(document)"
                >
                  ✏️
                </button>
                <button
                  class="icon-button danger"
                  type="button"
                  title="Удалить документ"
                  aria-label="Удалить документ"
                  @click="remove(document)"
                >
                  🗑️
                </button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
      <p v-else class="muted">За выбранный месяц документов нет.</p>
    </div>

    <Teleport to="body">
      <div
        v-if="showForm"
        class="document-modal-backdrop"
        @click.self="!saving && closeForm()"
      >
        <div
          v-resize-persist="'subdivision-task-performance-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="task-document-title"
        >
          <div class="modal-header">
            <h2 id="task-document-title" class="modal-title">
              {{ editingId === null ? 'Новый документ' : `Документ ${editingNumber}` }}
            </h2>
            <span v-if="editingId !== null" class="modal-document-id" title="Технический ID документа">
              ID <code>{{ editingId }}</code>
            </span>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="saving"
              @click="closeForm"
            >
              ✕
            </button>
          </div>

          <form @submit.prevent="save">
            <p v-if="formError" class="error modal-error">{{ formError }}</p>

            <div class="document-fields">
              <div class="form-field">
                <label for="task-document-month">Месяц</label>
                <input
                  id="task-document-month"
                  v-model="form.periodMonth"
                  type="month"
                  required
                />
              </div>
              <div class="form-field">
                <label for="task-document-executor">Подразделение-исполнитель</label>
                <SearchableSubdivisionSelect
                  id="task-document-executor"
                  v-model.number="form.executorId"
                  :subdivisions="subdivisions"
                  :recent-ids="recentSubdivisionIds"
                  placeholder="Найдите подразделение по названию"
                  aria-label="Подразделение-исполнитель"
                  @change="onExecutorChange"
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
                ➕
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
                        :subdivisions="subdivisions"
                        :recent-ids="recentSubdivisionIds"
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
                        🗑️
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="form-footer">
              <span class="muted">Суммы и описание задачи в документ пока не включаются.</span>
              <div class="actions">
                <button type="submit" class="primary" :disabled="saving">
                  {{ saving ? 'Сохранение…' : 'Сохранить' }}
                </button>
                <button type="button" :disabled="saving" @click="closeForm">
                  Отмена
                </button>
              </div>
            </div>
          </form>
        </div>
      </div>
    </Teleport>
  </div>
</template>

<style scoped>
.page-note {
  margin: -8px 0 20px;
  max-width: 820px;
}

.period-controls {
  display: grid;
  grid-template-columns: minmax(220px, 360px);
  margin-bottom: 20px;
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
  grid-template-columns: minmax(170px, 0.7fr) minmax(260px, 1.3fr);
  gap: 16px;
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
