<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { subdivisionsApi } from '../api/subdivisions'
import { subdivisionTaskPerformanceApi } from '../api/subdivisionTaskPerformance'

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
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

const documents = ref([])
const subdivisions = ref([])
const loading = ref(false)
const error = ref('')
const saving = ref(false)
const formError = ref('')
const selectedMonth = ref(currentMonth())
const showForm = ref(false)
const editingId = ref(null)
const form = reactive({
  periodMonth: '',
  executorId: '',
  recipientIds: [],
})

const canCreate = computed(() => subdivisions.value.length >= 2)

async function initialize() {
  loading.value = true
  error.value = ''

  try {
    const { year, month } = monthParts()
    const [subdivisionItems, documentItems] = await Promise.all([
      subdivisionsApi.getAll(),
      subdivisionTaskPerformanceApi.getByMonth(year, month),
    ])
    subdivisions.value = subdivisionItems.filter((item) => !item.isFolder)
    documents.value = documentItems
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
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

function openCreate() {
  editingId.value = null
  form.periodMonth = selectedMonth.value
  form.executorId = subdivisions.value[0]?.id ?? ''
  form.recipientIds = []
  formError.value = ''
  showForm.value = true
}

function openEdit(document) {
  editingId.value = document.id
  form.periodMonth = document.periodMonth.slice(0, 7)
  form.executorId = document.executorSubdivisionId
  form.recipientIds = document.recipients.map((item) => item.subdivisionId)
  formError.value = ''
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editingId.value = null
  formError.value = ''
}

function onExecutorChange() {
  const executorId = Number(form.executorId)
  form.recipientIds = form.recipientIds.filter((id) => Number(id) !== executorId)
}

async function save() {
  if (!form.periodMonth || !form.executorId || !form.recipientIds.length) {
    formError.value = 'Укажите месяц, исполнителя и хотя бы одного получателя.'
    return
  }

  saving.value = true
  formError.value = ''
  const payload = {
    periodMonth: `${form.periodMonth}-01`,
    executorSubdivisionId: Number(form.executorId),
    recipientSubdivisionIds: form.recipientIds.map(Number),
  }

  try {
    const saved =
      editingId.value === null
        ? await subdivisionTaskPerformanceApi.create(payload)
        : await subdivisionTaskPerformanceApi.update(editingId.value, payload)
    selectedMonth.value = saved.periodMonth.slice(0, 7)
    closeForm()
    await loadDocuments()
  } catch (e) {
    formError.value = e.message
  } finally {
    saving.value = false
  }
}

async function remove(document) {
  const label = `${document.executorSubdivisionName}, ${formatPeriod(document.periodMonth)}`
  if (!confirm(`Удалить документ выполнения задач: ${label}?`)) return

  error.value = ''
  try {
    await subdivisionTaskPerformanceApi.remove(document.id)
    await loadDocuments()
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
            <td class="nowrap">№{{ document.id }}</td>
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
        <div class="card document-modal" role="dialog" aria-modal="true" aria-labelledby="task-document-title">
          <div class="modal-header">
            <h2 id="task-document-title" class="modal-title">
              {{ editingId === null ? 'Новый документ' : `Документ №${editingId}` }}
            </h2>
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
                <select
                  id="task-document-executor"
                  v-model.number="form.executorId"
                  required
                  @change="onExecutorChange"
                >
                  <option v-for="item in subdivisions" :key="item.id" :value="item.id">
                    {{ item.name }}
                  </option>
                </select>
              </div>
            </div>

            <div class="recipients-header">
              <div>
                <h3>Подразделения-получатели</h3>
                <p class="muted recipients-note">Отметьте одно или несколько подразделений.</p>
              </div>
              <span class="selection-count">Выбрано: {{ form.recipientIds.length }}</span>
            </div>

            <div class="recipients-list" role="group" aria-label="Подразделения-получатели">
              <label
                v-for="item in subdivisions"
                :key="item.id"
                class="recipient-option"
                :class="{ disabled: item.id === Number(form.executorId) }"
              >
                <input
                  v-model="form.recipientIds"
                  type="checkbox"
                  :value="item.id"
                  :disabled="item.id === Number(form.executorId)"
                />
                <span>{{ item.name }}</span>
              </label>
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

.selection-count {
  flex-shrink: 0;
  color: var(--muted);
  font-size: 0.82rem;
}

.recipients-list {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 6px;
  max-height: 260px;
  padding: 12px;
  overflow-y: auto;
  border: 1px solid var(--border);
  border-radius: 8px;
  background: #f8fafc;
}

.recipient-option {
  display: flex;
  align-items: center;
  gap: 8px;
  min-height: 34px;
  padding: 6px 8px;
  border: 1px solid transparent;
  border-radius: 6px;
  background: #ffffff;
  cursor: pointer;
}

.recipient-option:hover {
  border-color: #bfdbfe;
  background: #eff6ff;
}

.recipient-option.disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.recipient-option.disabled:hover {
  border-color: transparent;
  background: #ffffff;
}

.recipient-option input {
  width: 16px;
  height: 16px;
  flex-shrink: 0;
  margin: 0;
}

.form-footer {
  margin-top: 16px;
}

.form-footer > .muted {
  max-width: 360px;
  font-size: 0.82rem;
}

@media (max-width: 700px) {
  .document-fields,
  .recipients-list {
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
