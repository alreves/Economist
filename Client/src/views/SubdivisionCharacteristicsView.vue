<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import {
  subdivisionCharacteristicDocumentsApi,
  subdivisionCharacteristicsApi,
} from '../api/subdivisionCharacteristics'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import {
  currentMonth,
  createPeriod,
  formatPeriodSummary,
  localDateString,
  periodQuery,
} from '../utils/period'
import {
  hasGlobalPeriod,
  setGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const valueFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 8,
})

function formatDate(value) {
  if (!value) return '—'
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString('ru-RU')
}

function formatDateTime(value) {
  return value ? new Date(value).toLocaleString('ru-RU') : '—'
}

function formatValue(value) {
  return valueFormatter.format(Number(value))
}

const activeTab = ref('documents')
const error = ref('')
const loading = ref(false)
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const registerSortBy = ref('Date')
const registerSortDirection = ref('Descending')

const characteristics = ref([])
const subdivisions = ref([])
const documents = ref([])
const registerEntries = ref([])

const showCharacteristicForm = ref(false)
const editingCharacteristicId = ref(null)
const savingCharacteristic = ref(false)
const characteristicFormError = ref('')
const characteristicForm = reactive({ name: '', unit: '' })

const showDocumentForm = ref(false)
const editingDocumentId = ref(null)
const editingDocumentNumber = ref('')
const savingDocument = ref(false)
const registerLoading = ref(false)
const documentForm = reactive({
  effectiveDate: localDateString(),
  createdBy: '',
  updatedBy: '',
  lines: [],
})
const documentFormOptions = ref({ subdivisions: [], characteristics: [] })
const documentFormLoading = ref(false)
let documentFormRequestId = 0

const selectedPeriod = useGlobalPeriod()
const registerShowHistory = ref(false)
const registerSubdivisionId = ref('')
const registerCharacteristicId = ref('')
const subdivisionSelectOptions = computed(() =>
  subdivisions.value.map((item) => ({ value: item.id, label: item.name })),
)
const characteristicSelectOptions = computed(() =>
  characteristics.value.map((item) => ({
    value: item.id,
    label: `${item.name}${item.unit ? ` (${item.unit})` : ''}`,
  })),
)
const filterSummary = computed(() => {
  const subdivision = subdivisions.value.find(
    (item) => String(item.id) === String(registerSubdivisionId.value),
  )
  const characteristic = characteristics.value.find(
    (item) => String(item.id) === String(registerCharacteristicId.value),
  )
  return [
    registerShowHistory.value
      ? `История: ${formatPeriodSummary(selectedPeriod.value)}`
      : `На конец периода: ${formatPeriodSummary(selectedPeriod.value)}`,
    subdivision ? `Подразделение: ${subdivision.name}` : 'Все подразделения',
    characteristic ? `Характеристика: ${characteristic.name}` : 'Все характеристики',
  ]
})
const documentSubdivisionSelectOptions = computed(() =>
  documentFormOptions.value.subdivisions.map((item) => ({ value: item.id, label: item.name })),
)
const documentCharacteristicSelectOptions = computed(() =>
  documentFormOptions.value.characteristics.map((item) => ({
    value: item.id,
    label: `${item.name}${item.unit ? ` (${item.unit})` : ''}`,
  })),
)

async function initialize() {
  loading.value = true
  error.value = ''
  if (!hasGlobalPeriod()) {
    setGlobalPeriod(createPeriod(currentMonth()))
  }
  try {
    await loadWorkspace()
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadWorkspace() {
  const { from } = periodQuery(selectedPeriod.value)
  const asOfDate = registerShowHistory.value
    ? null
    : selectedPeriod.value.to || null
  const historyTo = registerShowHistory.value
    ? selectedPeriod.value.to || null
    : null
  const workspace = await uiWorkspacesApi.getSubdivisionCharacteristics(
    asOfDate,
    registerSubdivisionId.value,
    registerCharacteristicId.value,
    registerShowHistory.value,
    sortBy.value,
    sortDirection.value,
    registerSortBy.value,
    registerSortDirection.value,
    registerShowHistory.value ? from : null,
    historyTo,
  )
  subdivisions.value = workspace.subdivisions
  characteristics.value = workspace.characteristics
  documents.value = workspace.documents
  registerEntries.value = workspace.registerEntries
}

async function loadRegister() {
  registerLoading.value = true
  error.value = ''
  try {
    await loadWorkspace()
  } catch (e) {
    error.value = e.message
  } finally {
    registerLoading.value = false
  }
}

function changeSort({ field, direction }) {
  sortBy.value = field
  sortDirection.value = direction
  return loadWorkspace()
}

function changeRegisterSort({ field, direction }) {
  registerSortBy.value = field
  registerSortDirection.value = direction
  return loadRegister()
}

function openCreateCharacteristic() {
  characteristicFormError.value = ''
  editingCharacteristicId.value = null
  characteristicForm.name = ''
  characteristicForm.unit = ''
  showCharacteristicForm.value = true
}

function openEditCharacteristic(item) {
  characteristicFormError.value = ''
  editingCharacteristicId.value = item.id
  characteristicForm.name = item.name
  characteristicForm.unit = item.unit ?? ''
  showCharacteristicForm.value = true
}

function closeCharacteristicForm() {
  showCharacteristicForm.value = false
  editingCharacteristicId.value = null
  characteristicFormError.value = ''
}

async function saveCharacteristic() {
  savingCharacteristic.value = true
  characteristicFormError.value = ''
  const payload = {
    name: characteristicForm.name,
    unit: characteristicForm.unit || null,
  }

  try {
    if (editingCharacteristicId.value === null) {
      await subdivisionCharacteristicsApi.create(payload)
    } else {
      await subdivisionCharacteristicsApi.update(editingCharacteristicId.value, payload)
    }
    closeCharacteristicForm()
    await loadWorkspace()
  } catch (e) {
    characteristicFormError.value = e.message
  } finally {
    savingCharacteristic.value = false
  }
}

async function removeCharacteristic(item) {
  if (!confirm(`Удалить характеристику «${item.name}»?`)) return
  error.value = ''
  try {
    await subdivisionCharacteristicsApi.remove(item.id)
    await loadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

function createDefaultLine() {
  const used = new Set(
    documentForm.lines.map((line) => `${line.subdivisionId}:${line.characteristicId}`),
  )
  const subdivision =
    documentFormOptions.value.subdivisions.find((item) =>
      documentFormOptions.value.characteristics.some(
        (characteristic) => !used.has(`${item.id}:${characteristic.id}`),
      ),
    ) ?? documentFormOptions.value.subdivisions[0]
  const characteristic =
    documentFormOptions.value.characteristics.find(
      (item) => !used.has(`${subdivision?.id}:${item.id}`),
    ) ?? documentFormOptions.value.characteristics[0]

  return {
    id: null,
    subdivisionId: subdivision?.id ?? '',
    characteristicId: characteristic?.id ?? '',
    value: 0,
  }
}

function openCreateDocument() {
  return openDocumentForm(null, localDateString())
}

function openEditDocument(document) {
  return openDocumentForm(document.id)
}

async function openDocumentForm(documentId, effectiveDate = null) {
  const requestId = ++documentFormRequestId
  error.value = ''
  editingDocumentId.value = documentId
  editingDocumentNumber.value = ''
  documentFormLoading.value = true
  showDocumentForm.value = true

  try {
    const data = await uiWorkspacesApi.getSubdivisionCharacteristicDocumentForm(
      documentId,
      effectiveDate,
    )
    if (requestId !== documentFormRequestId) return
    documentFormOptions.value = {
      subdivisions: data.subdivisions,
      characteristics: data.characteristics,
    }
    editingDocumentId.value = data.id
    editingDocumentNumber.value = data.documentNumber || ''
    documentForm.effectiveDate = data.effectiveDate
    documentForm.createdBy = data.createdBy ?? ''
    documentForm.updatedBy = data.updatedBy ?? ''
    documentForm.lines.splice(
      0,
      documentForm.lines.length,
      ...data.lines.map((line) => ({
        id: line.id,
        subdivisionId: line.subdivisionId ?? '',
        characteristicId: line.characteristicId ?? '',
        value: line.value ?? '',
      })),
    )
  } catch (e) {
    if (requestId === documentFormRequestId) {
      error.value = e.message
    }
  } finally {
    if (requestId === documentFormRequestId) {
      documentFormLoading.value = false
    }
  }
}

function closeDocumentForm() {
  documentFormRequestId += 1
  showDocumentForm.value = false
  editingDocumentId.value = null
  editingDocumentNumber.value = ''
  documentForm.createdBy = ''
  documentForm.updatedBy = ''
  documentFormLoading.value = false
  documentFormOptions.value = { subdivisions: [], characteristics: [] }
}

function addDocumentLine() {
  documentForm.lines.push(createDefaultLine())
}

function removeDocumentLine(index) {
  documentForm.lines.splice(index, 1)
}

async function saveDocument() {
  if (documentFormLoading.value) return
  if (
    !documentForm.effectiveDate
    || !documentForm.lines.length
    || documentForm.lines.some(
      (line) =>
        !line.subdivisionId
        || !line.characteristicId
        || line.value === ''
        || line.value === null
        || !Number.isFinite(Number(line.value)),
    )
  ) {
    error.value = 'Заполните дату и все строки документа.'
    return
  }

  savingDocument.value = true
  error.value = ''
  const payload = {
    effectiveDate: documentForm.effectiveDate,
    lines: documentForm.lines.map((line) => ({
      id: line.id,
      subdivisionId: Number(line.subdivisionId),
      characteristicId: Number(line.characteristicId),
      value: Number(line.value),
    })),
  }

  try {
    if (editingDocumentId.value === null) {
      await subdivisionCharacteristicDocumentsApi.create(payload)
    } else {
      await subdivisionCharacteristicDocumentsApi.update(editingDocumentId.value, payload)
    }
    closeDocumentForm()
    await loadWorkspace()
  } catch (e) {
    error.value = e.message
  } finally {
    savingDocument.value = false
  }
}

async function removeDocument(document) {
  if (!confirm(`Удалить документ ${document.documentNumber} от ${formatDate(document.effectiveDate)}?`)) return
  error.value = ''
  try {
    await subdivisionCharacteristicDocumentsApi.remove(document.id)
    await loadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <PageHeader title="Характеристики подразделений">
      <template #actions>
      <button
        class="icon-button page-action primary"
        type="button"
        title="Создать документ"
        aria-label="Создать документ"
        @click="openCreateDocument"
      >
        <i class="fi fi-rr-add" aria-hidden="true"></i>
      </button>
      </template>
    </PageHeader>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="tabs" role="tablist" aria-label="Разделы характеристик подразделений">
      <button
        type="button"
        role="tab"
        :aria-selected="activeTab === 'documents'"
        :class="{ active: activeTab === 'documents' }"
        @click="activeTab = 'documents'"
      >
        Документы
        <span class="tab-count">{{ documents.length }}</span>
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="activeTab === 'catalog'"
        :class="{ active: activeTab === 'catalog' }"
        @click="activeTab = 'catalog'"
      >
        Справочник
        <span class="tab-count">{{ characteristics.length }}</span>
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="activeTab === 'register'"
        :class="{ active: activeTab === 'register' }"
        @click="activeTab = 'register'"
      >
        Регистр
        <span class="tab-count">{{ registerEntries.length }}</span>
      </button>
    </div>

    <section v-if="activeTab === 'catalog'" class="card tab-panel">
      <div class="section-header">
        <div>
          <h2>Справочник характеристик</h2>
          <p class="muted section-note">
            Наименование задаёт смысл числового значения, единица измерения используется при отображении.
          </p>
        </div>
        <button
          type="button"
          class="icon-button page-action primary"
          title="Создать характеристику"
          aria-label="Создать характеристику"
          @click="openCreateCharacteristic"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
      </div>

      <DataTableTools
        table-id="subdivision-characteristics-catalog"
        export-name="Справочник характеристик подразделений"
      />

      <p v-if="loading" class="muted">Загрузка…</p>
      <div v-else-if="characteristics.length" class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Наименование</th>
              <th>Единица измерения</th>
              <th>Изменено</th>
              <th class="action-column">Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="item in characteristics"
              :key="item.id"
              class="editable-row"
              @dblclick="openEditCharacteristic(item)"
            >
              <td>{{ item.name }}</td>
              <td>{{ item.unit || '—' }}</td>
              <td>{{ formatDateTime(item.updatedAt || item.createdAt) }}</td>
              <td>
                <div class="actions" @dblclick.stop>
                  <button
                    class="icon-button"
                    type="button"
                    title="Редактировать"
                    aria-label="Редактировать"
                    @click="openEditCharacteristic(item)"
                  >
                    <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                  </button>
                  <button
                    class="icon-button danger"
                    type="button"
                    title="Удалить"
                    aria-label="Удалить"
                    @click="removeCharacteristic(item)"
                  >
                    <i class="fi fi-rr-trash" aria-hidden="true"></i>
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p v-else class="muted">Характеристик пока нет.</p>
    </section>

    <section v-else-if="activeTab === 'documents'" class="card tab-panel">
      <div class="section-header">
        <div>
          <h2>Документы изменения значений</h2>
          <p class="muted section-note">
            Документ устанавливает значения начиная с указанной даты. Для каждой пары подразделения и характеристики на одну дату допускается один документ.
          </p>
        </div>
      </div>

      <DataTableTools
        table-id="subdivision-characteristics-documents"
        export-name="Документы характеристик подразделений"
      />

      <p v-if="loading" class="muted">Загрузка…</p>
      <div v-else-if="documents.length" class="table-wrap">
        <table>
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
                  label="Дата вступления в силу"
                  :sort-by="sortBy"
                  :sort-direction="sortDirection"
                  @sort="changeSort"
                />
              </th>
              <th class="action-column">Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="document in documents"
              :key="document.id"
              class="editable-row"
              @dblclick="openEditDocument(document)"
            >
              <td class="nowrap">{{ document.documentNumber }}</td>
              <td class="nowrap">{{ formatDate(document.effectiveDate) }}</td>
              <td>
                <div class="actions" @dblclick.stop>
                  <button
                    class="icon-button"
                    type="button"
                    title="Редактировать документ"
                    aria-label="Редактировать документ"
                    @click="openEditDocument(document)"
                  >
                    <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                  </button>
                  <button
                    class="icon-button danger"
                    type="button"
                    title="Удалить документ"
                    aria-label="Удалить документ"
                    @click="removeDocument(document)"
                  >
                    <i class="fi fi-rr-trash" aria-hidden="true"></i>
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p v-else class="muted">Документов пока нет.</p>
    </section>

    <section v-else class="card tab-panel">
      <div class="section-header">
        <div>
          <h2>Регистр значений</h2>
          <p class="muted section-note">
            На выбранную дату показывается последнее действующее значение. Режим истории показывает все сохранённые изменения.
          </p>
        </div>
      </div>

      <FilterPanel
        :summary="filterSummary"
        table-id="subdivision-characteristics-register"
      >
        <div class="register-controls">
        <div class="form-field">
          <label>{{ registerShowHistory ? 'Период изменений' : 'Период' }}</label>
          <PeriodRangePicker
            id-prefix="characteristic-register-period"
            v-model="selectedPeriod"
            @change="loadRegister"
          />
        </div>
        <div class="form-field">
          <label for="characteristic-register-subdivision">Подразделение</label>
          <AppSelect
            id="characteristic-register-subdivision"
            v-model="registerSubdivisionId"
            :options="subdivisionSelectOptions"
            empty-label="Все подразделения"
            aria-label="Фильтр по подразделению"
            @change="loadRegister"
          />
        </div>
        <div class="form-field">
          <label for="characteristic-register-characteristic">Характеристика</label>
          <AppSelect
            id="characteristic-register-characteristic"
            v-model="registerCharacteristicId"
            :options="characteristicSelectOptions"
            empty-label="Все характеристики"
            aria-label="Фильтр по характеристике"
            @change="loadRegister"
          />
        </div>
        </div>

        <label class="history-toggle">
          <input v-model="registerShowHistory" type="checkbox" @change="loadRegister" />
          Показать все изменения без свёртки на дату
        </label>
      </FilterPanel>

      <DataTableTools
        table-id="subdivision-characteristics-register"
        export-name="Регистр характеристик подразделений"
      />

      <p v-if="registerLoading" class="muted">Загрузка…</p>
      <div v-else-if="registerEntries.length" class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>
                <SortableTableHeader
                  field="Date"
                  label="Действует с"
                  :sort-by="registerSortBy"
                  :sort-direction="registerSortDirection"
                  @sort="changeRegisterSort"
                />
              </th>
              <th>
                <SortableTableHeader
                  field="Subdivision"
                  label="Подразделение"
                  :sort-by="registerSortBy"
                  :sort-direction="registerSortDirection"
                  @sort="changeRegisterSort"
                />
              </th>
              <th>Характеристика</th>
              <th>Значение</th>
              <th>Документ</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="entry in registerEntries" :key="entry.id">
              <td class="nowrap">{{ formatDate(entry.effectiveDate) }}</td>
              <td>{{ entry.subdivisionName }}</td>
              <td>{{ entry.characteristicName }}</td>
              <td class="number-cell">
                {{ formatValue(entry.value) }}{{ entry.unit ? ` ${entry.unit}` : '' }}
              </td>
              <td class="nowrap">{{ entry.documentNumber }}</td>
            </tr>
          </tbody>
        </table>
      </div>
      <p v-else class="muted">
        {{ registerShowHistory ? 'В регистре пока нет записей.' : 'На выбранную дату значений нет.' }}
      </p>
    </section>

    <Teleport to="body">
      <div
        v-if="showCharacteristicForm"
        class="characteristic-modal-backdrop"
        @click.self="!savingCharacteristic && closeCharacteristicForm()"
      >
        <div
          v-resize-persist="'subdivision-characteristic-editor'"
          class="card characteristic-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="characteristic-modal-title"
        >
          <div class="modal-header">
            <h2 id="characteristic-modal-title" class="modal-title">
              {{ editingCharacteristicId === null ? 'Новая характеристика' : 'Изменение характеристики' }}
            </h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="savingCharacteristic"
              @click="closeCharacteristicForm"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <form @submit.prevent="saveCharacteristic">
            <p v-if="characteristicFormError" class="error modal-error">
              {{ characteristicFormError }}
            </p>
            <div class="characteristic-fields">
              <div class="form-field">
                <label for="characteristic-name">Наименование</label>
                <input
                  id="characteristic-name"
                  v-model="characteristicForm.name"
                  maxlength="200"
                  placeholder="Например, площадь"
                  required
                />
              </div>
              <div class="form-field">
                <label for="characteristic-unit">Единица измерения</label>
                <input
                  id="characteristic-unit"
                  v-model="characteristicForm.unit"
                  maxlength="50"
                  placeholder="Например, м²"
                />
              </div>
            </div>
            <div class="actions characteristic-actions">
              <button type="submit" class="primary" :disabled="savingCharacteristic">
                {{ savingCharacteristic ? 'Сохранение…' : 'Сохранить' }}
              </button>
              <button
                type="button"
                :disabled="savingCharacteristic"
                @click="closeCharacteristicForm"
              >
                Отмена
              </button>
            </div>
          </form>
        </div>
      </div>
    </Teleport>

    <Teleport to="body">
      <div
        v-if="showDocumentForm"
        class="document-modal-backdrop"
        @click.self="!savingDocument && closeDocumentForm()"
      >
        <div
          v-resize-persist="'subdivision-characteristic-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="document-title"
        >
          <div class="modal-header">
            <h2 id="document-title" class="modal-title">
              {{ editingDocumentId === null ? 'Новый документ' : `Документ ${editingDocumentNumber}` }}
            </h2>
            <button
              class="icon-button modal-close"
              type="button"
              aria-label="Закрыть"
              :disabled="savingDocument"
              @click="closeDocumentForm"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <p v-if="documentFormLoading" class="muted">Загрузка документа…</p>
          <form v-if="!documentFormLoading" @submit.prevent="saveDocument">
            <p v-if="error" class="error modal-error">{{ error }}</p>

            <DocumentEditorTabs
              :document-id="editingDocumentId"
              :created-by="documentForm.createdBy"
              :updated-by="documentForm.updatedBy"
            >

            <div class="document-date-field">
              <div class="form-field">
                <label for="document-effective-date">Дата вступления в силу</label>
                <input
                  id="document-effective-date"
                  v-model="documentForm.effectiveDate"
                  type="date"
                  required
                />
              </div>
            </div>

            <div class="lines-header">
              <h3>Значения характеристик</h3>
              <button
                class="icon-button"
                type="button"
                title="Добавить строку"
                aria-label="Добавить строку"
                :disabled="!documentSubdivisionSelectOptions.length || !documentCharacteristicSelectOptions.length || documentForm.lines.length >= 100"
                @click="addDocumentLine"
              >
                <i class="fi fi-rr-add" aria-hidden="true"></i>
              </button>
            </div>

            <div class="lines-wrap">
              <table class="lines-table">
                <thead>
                  <tr>
                    <th>Подразделение</th>
                    <th>Характеристика</th>
                    <th class="value-column">Значение</th>
                    <th class="line-action-column" />
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(line, index) in documentForm.lines" :key="line.id ?? `new-${index}`">
                    <td>
                      <AppSelect
                        v-model="line.subdivisionId"
                        :options="documentSubdivisionSelectOptions"
                        placeholder="Выберите подразделение"
                        aria-label="Подразделение"
                      />
                    </td>
                    <td>
                      <AppSelect
                        v-model="line.characteristicId"
                        :options="documentCharacteristicSelectOptions"
                        placeholder="Выберите характеристику"
                        aria-label="Характеристика"
                      />
                    </td>
                    <td>
                      <input
                        v-model.number="line.value"
                        type="number"
                        step="any"
                        required
                        :aria-label="`Значение в строке ${index + 1}`"
                      />
                    </td>
                    <td class="line-action-cell">
                      <button
                        class="icon-button danger"
                        type="button"
                        title="Удалить строку"
                        aria-label="Удалить строку"
                        :disabled="documentForm.lines.length === 1"
                        @click="removeDocumentLine(index)"
                      >
                        <i class="fi fi-rr-trash" aria-hidden="true"></i>
                      </button>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div class="form-footer">
              <span class="muted">Изменения будут сохранены в регистре вместе с документом.</span>
              <div class="actions">
                <button type="submit" class="primary" :disabled="savingDocument">
                  {{ savingDocument ? 'Сохранение…' : 'Сохранить' }}
                </button>
                <button type="button" :disabled="savingDocument" @click="closeDocumentForm">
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
.tabs {
  display: flex;
  gap: 4px;
  margin-bottom: -1px;
  padding-left: 4px;
  border-bottom: 1px solid var(--border);
}

.tabs button {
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

.tabs button:hover {
  color: var(--text);
  background: #f3f4f6;
}

.tabs button.active {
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

.tabs button.active .tab-count {
  background: var(--accent);
  color: #fff;
}

.tab-panel {
  border-top-left-radius: 0;
  border-top-right-radius: 0;
}

.section-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 16px;
}

.section-header h2 {
  margin: 0 0 4px;
  font-size: 1.1rem;
}

.section-note {
  margin: 0;
  max-width: 780px;
  font-size: 0.88rem;
}

.table-wrap,
.lines-wrap {
  overflow-x: auto;
}

.action-column {
  width: 110px;
}

.nowrap {
  white-space: nowrap;
}

.register-controls {
  display: grid;
  grid-template-columns: repeat(3, minmax(180px, 1fr));
  gap: 16px;
  margin-bottom: 0;
}

.register-controls .form-field {
  margin-bottom: 0;
}

.date-filter-input {
  height: 40px;
  padding: 7px 11px;
  border-color: #cbd5e1;
  font-size: 1rem;
  font-weight: 500;
}

.history-toggle {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  margin: 10px 0 0;
  color: var(--muted);
  font-size: 0.9rem;
  cursor: pointer;
}

.history-toggle input {
  width: auto;
}

.number-cell {
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.characteristic-modal-backdrop {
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

.characteristic-modal {
  width: min(620px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.characteristic-fields {
  display: grid;
  grid-template-columns: minmax(220px, 2fr) minmax(180px, 1fr);
  gap: 16px;
}

.characteristic-actions {
  margin-top: 4px;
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
  width: min(900px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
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

.document-date-field {
  width: 210px;
}

.modal-error {
  padding: 8px 10px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
}

.lines-header {
  margin: 4px 0 10px;
}

.lines-header h3 {
  margin: 0;
  font-size: 0.95rem;
}

.lines-wrap {
  border: 1px solid var(--border);
  border-radius: 8px;
}

.lines-table {
  min-width: 650px;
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

.lines-table select,
.lines-table input {
  height: 34px;
  padding: 5px 8px;
}

.value-column {
  width: 170px;
}

.line-action-column {
  width: 44px;
}

.line-action-cell {
  text-align: right;
}

.form-footer {
  margin-top: 16px;
}

.form-footer > .muted {
  font-size: 0.85rem;
}

@media (max-width: 820px) {
  .register-controls {
    grid-template-columns: 1fr;
  }

  .section-header,
  .form-footer {
    align-items: flex-start;
    flex-direction: column;
  }
}

@media (max-width: 620px) {
  .characteristic-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .characteristic-fields {
    grid-template-columns: 1fr;
  }

  .document-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .tabs {
    overflow-x: auto;
  }

  .tabs button {
    white-space: nowrap;
  }
}
</style>
