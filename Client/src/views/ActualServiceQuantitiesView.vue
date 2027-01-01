<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import AppSelect from '../components/AppSelect.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import SearchableSubdivisionSelect from '../components/SearchableSubdivisionSelect.vue'
import SortableTableHeader from '../components/SortableTableHeader.vue'
import { actualServiceQuantitiesApi } from '../api/actualServiceQuantities'
import { providedServicesApi } from '../api/providedServices'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { useServerPagination } from '../composables/useServerPagination'
import { buildGroupOptions } from '../utils/hierarchy'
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
const quantityFormatter = new Intl.NumberFormat('ru-RU', {
  maximumFractionDigits: 4,
})
let nextLineKey = 1

function formatPeriod(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function formatQuantity(value) {
  return quantityFormatter.format(Number(value) || 0)
}

const activeTab = ref('documents')
const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const sortBy = ref('Date')
const sortDirection = ref('Descending')
const serviceParentId = ref(null)
const documents = ref([])
const services = ref({ children: [], path: [], all: [] })
const loading = ref(false)
const error = ref('')

const currentServices = computed(() =>
  [...services.value.children].sort((a, b) => {
    if (a.isFolder !== b.isFolder) return a.isFolder ? -1 : 1
    return a.name.localeCompare(b.name, 'ru')
  }),
)
const serviceItemCount = computed(
  () => services.value.all.filter((item) => !item.isFolder).length,
)
const filterSummary = computed(() => [formatPeriodSummary(selectedPeriod.value)])

const showServiceForm = ref(false)
const editingServiceId = ref(null)
const savingService = ref(false)
const serviceFormError = ref('')
const serviceForm = reactive({ name: '', isFolder: false, parentId: '' })
const serviceFormTitle = computed(() => {
  if (editingServiceId.value !== null) {
    return serviceForm.isFolder ? 'Редактировать группу' : 'Редактировать услугу'
  }
  return serviceForm.isFolder ? 'Новая группа' : 'Новая услуга'
})
const parentGroupOptions = computed(() =>
  buildGroupOptions(services.value.all, editingServiceId.value),
)

const showDocumentForm = ref(false)
const editingDocumentId = ref(null)
const editingDocumentNumber = ref('')
const documentFormLoading = ref(false)
const savingDocument = ref(false)
const documentFormError = ref('')
const documentForm = reactive({
  periodMonth: '',
  sourceSubdivisionId: '',
  providedServiceId: '',
  createdBy: '',
  updatedBy: '',
  lines: [],
})
const documentFormOptions = ref({
  subdivisions: [],
  services: [],
  recentSubdivisionIds: [],
})
let documentFormRequestId = 0

const subdivisionSelectOptions = computed(() =>
  documentFormOptions.value.subdivisions.map((item) => ({
    value: item.id,
    label: item.name,
  })),
)
const serviceSelectOptions = computed(() =>
  documentFormOptions.value.services.map((item) => ({
    value: item.id,
    label: item.fullPath,
  })),
)
const documentTotal = computed(() =>
  documentForm.lines.reduce((total, line) => total + (Number(line.quantity) || 0), 0),
)

async function initialize() {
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

async function loadWorkspace() {
  return loadWorkspaceForPeriod(true)
}

async function loadWorkspaceForPeriod(resolveLatest = false) {
  const hadPeriod = hasGlobalPeriod()
  const { from, to } = periodQuery(selectedPeriod.value)
  const workspace = await uiWorkspacesApi.getActualServiceQuantities(
    null,
    null,
    serviceParentId.value,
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
  services.value = workspace.services
}

async function reloadWorkspace() {
  loading.value = true
  error.value = ''
  try {
    await loadWorkspaceForPeriod()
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

function openCreateService(parentId = null) {
  editingServiceId.value = null
  serviceForm.name = ''
  serviceForm.isFolder = false
  serviceForm.parentId = parentId ?? ''
  serviceFormError.value = ''
  showServiceForm.value = true
}

function openCreateGroup(parentId = null) {
  editingServiceId.value = null
  serviceForm.name = ''
  serviceForm.isFolder = true
  serviceForm.parentId = parentId ?? ''
  serviceFormError.value = ''
  showServiceForm.value = true
}

function openEditService(item) {
  editingServiceId.value = item.id
  serviceForm.name = item.name
  serviceForm.isFolder = item.isFolder
  serviceForm.parentId = item.parentId ?? ''
  serviceFormError.value = ''
  showServiceForm.value = true
}

function closeServiceForm() {
  showServiceForm.value = false
  editingServiceId.value = null
  serviceFormError.value = ''
}

async function saveService() {
  if (!serviceForm.name.trim()) {
    serviceFormError.value = 'Укажите наименование.'
    return
  }

  savingService.value = true
  serviceFormError.value = ''
  const payload = {
    name: serviceForm.name.trim(),
    isFolder: serviceForm.isFolder,
    parentId: serviceForm.parentId === '' ? null : Number(serviceForm.parentId),
  }
  try {
    if (editingServiceId.value === null) {
      await providedServicesApi.create(payload)
    } else {
      await providedServicesApi.update(editingServiceId.value, payload)
    }
    closeServiceForm()
    await reloadWorkspace()
  } catch (e) {
    serviceFormError.value = e.message
  } finally {
    savingService.value = false
  }
}

async function removeService(item) {
  const suffix = item.isFolder ? ' со всеми вложенными элементами' : ''
  if (!confirm(`Удалить «${item.name}»${suffix}?`)) return

  error.value = ''
  try {
    await providedServicesApi.remove(item.id)
    await reloadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

function openFolder(item) {
  if (!item.isFolder) return
  serviceParentId.value = item.id
  activeTab.value = 'services'
  reloadWorkspace()
}

function goToFolder(id) {
  serviceParentId.value = id
  reloadWorkspace()
}

function goRoot() {
  serviceParentId.value = null
  reloadWorkspace()
}

function preferredSubdivisionId(excludedIds = []) {
  const excluded = new Set(excludedIds.map(Number))
  for (const subdivisionId of documentFormOptions.value.recentSubdivisionIds) {
    if (
      !excluded.has(Number(subdivisionId))
      && documentFormOptions.value.subdivisions.some((item) => item.id === subdivisionId)
    ) {
      return subdivisionId
    }
  }

  return (
    documentFormOptions.value.subdivisions.find((item) => !excluded.has(item.id))?.id ?? ''
  )
}

function openCreateDocument() {
  return openDocumentForm(null, `${selectedPeriod.value.from}-01`)
}

function openEditDocument(document) {
  return openDocumentForm(document.id)
}

async function openDocumentForm(documentId, periodMonth = null) {
  const requestId = ++documentFormRequestId
  editingDocumentId.value = documentId
  editingDocumentNumber.value = ''
  documentFormError.value = ''
  documentFormLoading.value = true
  showDocumentForm.value = true

  try {
    const data = await uiWorkspacesApi.getActualServiceQuantitiesForm(documentId, periodMonth)
    if (requestId !== documentFormRequestId) return
    documentFormOptions.value = {
      subdivisions: data.subdivisions,
      services: data.services,
      recentSubdivisionIds: data.recentSubdivisionIds,
    }
    editingDocumentId.value = data.id
    editingDocumentNumber.value = data.documentNumber || ''
    documentForm.periodMonth = data.periodMonth.slice(0, 7)
    documentForm.sourceSubdivisionId = data.sourceSubdivisionId ?? ''
    documentForm.providedServiceId = data.providedServiceId ?? ''
    documentForm.createdBy = data.createdBy ?? ''
    documentForm.updatedBy = data.updatedBy ?? ''
    documentForm.lines = data.lines.map((line) => ({
      key: nextLineKey++,
      recipientSubdivisionId: line.recipientSubdivisionId ?? '',
      quantity: Number(line.quantity) || 0,
    }))
  } catch (e) {
    if (requestId === documentFormRequestId) {
      documentFormError.value = e.message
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
  documentForm.sourceSubdivisionId = ''
  documentForm.providedServiceId = ''
  documentForm.lines = []
  documentFormError.value = ''
  documentFormLoading.value = false
  documentFormOptions.value = {
    subdivisions: [],
    services: [],
    recentSubdivisionIds: [],
  }
}

function onSourceChange() {
  const sourceId = Number(documentForm.sourceSubdivisionId)
  for (const row of documentForm.lines) {
    if (Number(row.recipientSubdivisionId) !== sourceId) continue
    const used = documentForm.lines
      .filter((line) => line !== row)
      .map((line) => Number(line.recipientSubdivisionId))
    row.recipientSubdivisionId = preferredSubdivisionId([sourceId, ...used])
  }
}

function addDocumentLine() {
  const used = documentForm.lines.map((line) => Number(line.recipientSubdivisionId))
  documentForm.lines.push({
    key: nextLineKey++,
    recipientSubdivisionId: preferredSubdivisionId([
      Number(documentForm.sourceSubdivisionId),
      ...used,
    ]),
    quantity: 1,
  })
}

function removeDocumentLine(index) {
  if (documentForm.lines.length > 1) {
    documentForm.lines.splice(index, 1)
  }
}

async function saveDocument() {
  if (documentFormLoading.value) return
  if (
    !documentForm.periodMonth
    || !documentForm.sourceSubdivisionId
    || !documentForm.providedServiceId
    || !documentForm.lines.length
  ) {
    documentFormError.value =
      'Укажите месяц, подразделение-источник, услугу и хотя бы одного получателя.'
    return
  }

  const sourceId = Number(documentForm.sourceSubdivisionId)
  const lines = documentForm.lines.map((line) => ({
    recipientSubdivisionId: Number(line.recipientSubdivisionId),
    quantity: Number(line.quantity),
  }))
  if (lines.some((line) => !Number.isInteger(line.recipientSubdivisionId) || line.recipientSubdivisionId <= 0)) {
    documentFormError.value = 'Выберите подразделение в каждой строке.'
    return
  }

  if (new Set(lines.map((line) => line.recipientSubdivisionId)).size !== lines.length) {
    documentFormError.value = 'Подразделения-получатели не должны повторяться.'
    return
  }

  if (lines.some((line) => line.recipientSubdivisionId === sourceId)) {
    documentFormError.value =
      'Подразделение-источник не может быть получателем собственных услуг.'
    return
  }

  if (
    lines.some(
      (line) =>
        !Number.isFinite(line.quantity)
        || line.quantity < 0.0001
        || line.quantity > 999999999.9999,
    )
  ) {
    documentFormError.value =
      'Количество должно быть в диапазоне от 0,0001 до 999 999 999,9999.'
    return
  }

  savingDocument.value = true
  documentFormError.value = ''
  const payload = {
    periodMonth: `${documentForm.periodMonth}-01`,
    sourceSubdivisionId: sourceId,
    providedServiceId: Number(documentForm.providedServiceId),
    lines,
  }
  try {
    const saved =
      editingDocumentId.value === null
        ? await actualServiceQuantitiesApi.create(payload)
        : await actualServiceQuantitiesApi.update(editingDocumentId.value, payload)
    const month = saved.periodMonth.slice(0, 7)
    setGlobalPeriod({ from: month, to: month })
    closeDocumentForm()
    await reloadWorkspace()
  } catch (e) {
    documentFormError.value = e.message
  } finally {
    savingDocument.value = false
  }
}

async function removeDocument(document) {
  const label = `${document.documentNumber}, ${document.sourceSubdivisionName}, ${document.providedServiceName}`
  if (!confirm(`Удалить документ ${label}?`)) return

  error.value = ''
  try {
    await actualServiceQuantitiesApi.remove(document.id)
    await reloadWorkspace()
  } catch (e) {
    error.value = e.message
  }
}

onMounted(initialize)
</script>

<template>
  <div>
    <PageHeader title="Фактическое количество оказанных услуг">
      <template #actions>
      <button
        class="icon-button page-action primary"
        type="button"
        title="Создать документ фактического количества оказанных услуг"
        aria-label="Создать документ фактического количества оказанных услуг"
        :disabled="loading"
        @click="openCreateDocument"
      >
        <i class="fi fi-rr-add" aria-hidden="true"></i>
      </button>
      </template>
    </PageHeader>

    <p v-if="error" class="error">{{ error }}</p>

    <div class="tabs" role="tablist" aria-label="Разделы фактического количества услуг">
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
        :aria-selected="activeTab === 'services'"
        :class="{ active: activeTab === 'services' }"
        @click="activeTab = 'services'"
      >
        Услуги
        <span class="tab-count">{{ serviceItemCount }}</span>
      </button>
    </div>

    <template v-if="activeTab === 'documents'">
      <FilterPanel
        :summary="filterSummary"
        table-id="actual-service-quantities-documents"
      >
        <div class="period-controls">
          <div class="form-field">
            <label>Период</label>
            <PeriodRangePicker
              id-prefix="actual-services-period"
              v-model="selectedPeriod"
              @change="reloadFromFirstPage"
            />
          </div>
        </div>
      </FilterPanel>

      <div class="card table-card">
        <DataTableTools
          table-id="actual-service-quantities-documents"
          export-name="Фактическое количество оказанных услуг"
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
                  label="Источник"
                  :sort-by="sortBy"
                  :sort-direction="sortDirection"
                  @sort="changeSort"
                />
              </th>
              <th>Услуга</th>
              <th>Получателей</th>
              <th>Количество</th>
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
              <td class="nowrap period-cell">{{ formatPeriod(document.periodMonth) }}</td>
              <td>{{ document.sourceSubdivisionName }}</td>
              <td>{{ document.providedServiceName }}</td>
              <td class="count-cell">{{ document.recipientCount }}</td>
              <td class="quantity-cell">{{ formatQuantity(document.totalQuantity) }}</td>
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
        <p v-else class="muted">За выбранный период документов нет.</p>
        <TablePagination
          :pagination="pagination"
          :disabled="loading"
          @change="changePage"
        />
      </div>
    </template>

    <section v-else class="catalog-panel">
      <div class="catalog-toolbar">
        <nav class="breadcrumbs" aria-label="Навигационная цепочка">
          <button class="crumb-link" type="button" @click="goRoot">Услуги</button>
          <template v-for="crumb in services.path" :key="crumb.id">
            <span class="crumb-sep" aria-hidden="true">/</span>
            <i class="fi fi-rr-folder crumb-icon" aria-hidden="true"></i>
            <button class="crumb-link" type="button" @click="goToFolder(crumb.id)">
              {{ crumb.name }}
            </button>
          </template>
        </nav>
        <div class="actions">
          <button
            class="icon-button page-action primary"
            type="button"
            title="Создать услугу"
            aria-label="Создать услугу"
            @click="openCreateService(serviceParentId)"
          >
            <i class="fi fi-rr-add" aria-hidden="true"></i>
          </button>
          <button
            class="icon-button page-action primary"
            type="button"
            title="Создать группу услуг"
            aria-label="Создать группу услуг"
            @click="openCreateGroup(serviceParentId)"
          >
            <i class="fi fi-rr-add-folder" aria-hidden="true"></i>
          </button>
        </div>
      </div>

      <div class="card table-card tab-panel">
        <DataTableTools
          table-id="actual-service-quantities-services"
          export-name="Справочник оказанных услуг"
        />
        <p v-if="loading" class="muted">Загрузка…</p>
        <table v-else-if="currentServices.length">
          <thead>
            <tr>
              <th>Наименование</th>
              <th>Тип</th>
              <th class="action-column">Действия</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="item in currentServices"
              :key="item.id"
              class="editable-row"
              @dblclick="openEditService(item)"
            >
              <td>
                <div v-if="item.isFolder" class="folder-cell">
                  <i class="fi fi-rr-folder folder-icon" aria-hidden="true"></i>
                  <button class="folder-link" type="button" @click="openFolder(item)">
                    {{ item.name }}
                  </button>
                </div>
                <span v-else>{{ item.name }}</span>
              </td>
              <td>
                <span v-if="item.isFolder" class="muted">Группа</span>
                <span v-else class="service-badge">Услуга</span>
              </td>
              <td>
                <div class="actions" @dblclick.stop>
                  <template v-if="item.isFolder">
                    <button
                      class="icon-button primary"
                      type="button"
                      title="Добавить услугу"
                      aria-label="Добавить услугу"
                      @click="openCreateService(item.id)"
                    >
                      <i class="fi fi-rr-add" aria-hidden="true"></i>
                    </button>
                    <button
                      class="icon-button primary"
                      type="button"
                      title="Добавить группу"
                      aria-label="Добавить группу"
                      @click="openCreateGroup(item.id)"
                    >
                      <i class="fi fi-rr-add-folder" aria-hidden="true"></i>
                    </button>
                  </template>
                  <button
                    class="icon-button"
                    type="button"
                    title="Редактировать"
                    aria-label="Редактировать"
                    @click="openEditService(item)"
                  >
                    <i class="fi fi-rr-pencil" aria-hidden="true"></i>
                  </button>
                  <button
                    class="icon-button danger"
                    type="button"
                    title="Удалить"
                    aria-label="Удалить"
                    @click="removeService(item)"
                  >
                    <i class="fi fi-rr-trash" aria-hidden="true"></i>
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
        <p v-else class="muted">В этом разделе пока нет групп и услуг.</p>
      </div>
    </section>

    <Teleport to="body">
      <div
        v-if="showDocumentForm"
        class="document-modal-backdrop"
        @click.self="!savingDocument && closeDocumentForm()"
      >
        <div
          v-resize-persist="'actual-service-quantity-document-editor'"
          class="card document-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="actual-service-document-title"
        >
          <div class="modal-header">
            <h2 id="actual-service-document-title" class="modal-title">
              {{ editingDocumentId === null ? 'Новый документ' : `Документ ${editingDocumentNumber}` }}
            </h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="savingDocument"
              @click="closeDocumentForm"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <p v-if="documentFormLoading" class="muted">Загрузка документа…</p>
          <form v-else @submit.prevent="saveDocument">
            <p v-if="documentFormError" class="error modal-error">{{ documentFormError }}</p>

            <DocumentEditorTabs
              :document-id="editingDocumentId"
              :created-by="documentForm.createdBy"
              :updated-by="documentForm.updatedBy"
            >
              <p v-if="!documentFormOptions.services.length" class="error">
                Сначала создайте хотя бы одну услугу в справочнике.
              </p>
              <p v-if="!documentFormOptions.subdivisions.length" class="error">
                Сначала создайте хотя бы одно подразделение.
              </p>

              <div class="document-fields">
                <div class="form-field">
                  <label for="actual-service-document-month">Месяц</label>
                  <input
                    id="actual-service-document-month"
                    v-model="documentForm.periodMonth"
                    type="month"
                    required
                  />
                </div>
                <div class="form-field">
                  <label for="actual-service-document-source">Подразделение-источник</label>
                  <SearchableSubdivisionSelect
                    id="actual-service-document-source"
                    v-model="documentForm.sourceSubdivisionId"
                    :subdivisions="documentFormOptions.subdivisions"
                    :recent-ids="documentFormOptions.recentSubdivisionIds"
                    placeholder="Найдите подразделение по названию"
                    aria-label="Подразделение-источник"
                    @change="onSourceChange"
                  />
                </div>
                <div class="form-field">
                  <label for="actual-service-document-service">Услуга</label>
                  <AppSelect
                    id="actual-service-document-service"
                    v-model="documentForm.providedServiceId"
                    :options="serviceSelectOptions"
                    placeholder="Выберите услугу"
                    aria-label="Услуга"
                  />
                </div>
              </div>

              <div class="lines-header">
                <div>
                  <h3>Подразделения и количество</h3>
                  <p class="muted lines-note">
                    Количество можно указывать дробным, до 4 знаков после запятой.
                  </p>
                </div>
                <button
                  class="icon-button primary"
                  type="button"
                  title="Добавить подразделение"
                  aria-label="Добавить подразделение"
                  :disabled="documentForm.lines.length >= 100"
                  @click="addDocumentLine"
                >
                  <i class="fi fi-rr-add" aria-hidden="true"></i>
                </button>
              </div>

              <div class="lines-wrap">
                <table class="lines-table">
                  <thead>
                    <tr>
                      <th>Подразделение-получатель</th>
                      <th class="quantity-column">Количество</th>
                      <th class="line-action-column" />
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="(row, index) in documentForm.lines" :key="row.key">
                      <td>
                        <SearchableSubdivisionSelect
                          v-model="row.recipientSubdivisionId"
                          :subdivisions="documentFormOptions.subdivisions"
                          :recent-ids="documentFormOptions.recentSubdivisionIds"
                          :disabled-ids="[Number(documentForm.sourceSubdivisionId)]"
                          placeholder="Найдите подразделение по названию"
                          :aria-label="`Подразделение-получатель в строке ${index + 1}`"
                        />
                      </td>
                      <td>
                        <input
                          v-model="row.quantity"
                          type="number"
                          min="0.0001"
                          max="999999999.9999"
                          step="0.0001"
                          :aria-label="`Количество в строке ${index + 1}`"
                          required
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
                <span class="total">
                  Итого:
                  <strong>{{ formatQuantity(documentTotal) }}</strong>
                </span>
                <div class="actions">
                  <button
                    type="submit"
                    class="primary"
                    :disabled="savingDocument || !documentFormOptions.services.length || !documentFormOptions.subdivisions.length"
                  >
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

    <Teleport to="body">
      <div
        v-if="showServiceForm"
        class="service-modal-backdrop"
        @click.self="!savingService && closeServiceForm()"
      >
        <div
          v-resize-persist="'provided-service-editor'"
          class="card service-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="provided-service-title"
        >
          <div class="modal-header">
            <h2 id="provided-service-title" class="modal-title">{{ serviceFormTitle }}</h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              :disabled="savingService"
              @click="closeServiceForm"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>

          <form @submit.prevent="saveService">
            <p v-if="serviceFormError" class="error modal-error">{{ serviceFormError }}</p>
            <div class="form-field">
              <label for="provided-service-name">Наименование</label>
              <input
                id="provided-service-name"
                v-model="serviceForm.name"
                maxlength="200"
                placeholder="Например, консультация"
                required
              />
            </div>
            <div class="form-field">
              <label for="provided-service-parent">Группа</label>
              <AppSelect
                id="provided-service-parent"
                v-model="serviceForm.parentId"
                :options="parentGroupOptions"
                empty-label="Верхний уровень"
                aria-label="Группа услуги"
              />
            </div>
            <div class="modal-actions">
              <button type="submit" class="primary" :disabled="savingService">
                {{ savingService ? 'Сохранение…' : 'Сохранить' }}
              </button>
              <button type="button" :disabled="savingService" @click="closeServiceForm">
                Отмена
              </button>
            </div>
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

.period-controls {
  display: grid;
  grid-template-columns: minmax(220px, 360px);
}

.period-controls .form-field {
  margin-bottom: 0;
}

.table-card,
.lines-wrap {
  overflow-x: auto;
}

.nowrap,
.quantity-cell,
.count-cell {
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

.quantity-cell {
  font-variant-numeric: tabular-nums;
  text-align: right;
}

.action-column {
  width: 170px;
}

.catalog-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin: 14px 0 12px;
}

.breadcrumbs {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 0.9rem;
}

.crumb-link {
  padding: 0;
  border: 0;
  background: transparent;
  color: #2563eb;
  font: inherit;
  cursor: pointer;
}

.crumb-link:hover {
  text-decoration: underline;
}

.crumb-sep {
  color: #9ca3af;
}

.crumb-icon,
.folder-icon {
  font-size: 1rem;
}

.folder-cell {
  display: flex;
  align-items: center;
  gap: 6px;
}

.folder-link {
  display: inline-flex;
  align-items: center;
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--text);
  font: inherit;
  cursor: pointer;
}

.folder-link:hover {
  color: var(--accent);
  text-decoration: underline;
}

.service-badge {
  display: inline-flex;
  padding: 2px 8px;
  border-radius: 999px;
  background: #eff6ff;
  color: #1d4ed8;
  font-size: 0.78rem;
}

.document-modal-backdrop,
.service-modal-backdrop {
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
  min-width: min(640px, calc(100vw - 40px));
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.service-modal {
  width: min(620px, 100%);
  max-height: calc(100vh - 40px);
  overflow-y: auto;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.modal-header,
.lines-header,
.form-footer,
.modal-actions {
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

.modal-error {
  padding: 8px 10px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
}

.document-fields {
  display: grid;
  grid-template-columns: minmax(0, 0.65fr) minmax(0, 1.15fr) minmax(0, 1.2fr);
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

.lines-header {
  align-items: flex-end;
  margin: 4px 0 10px;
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

.lines-table input,
.lines-table .app-select-input {
  height: 34px;
  padding-top: 5px;
  padding-bottom: 5px;
}

.quantity-column {
  width: 150px;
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

.total {
  color: var(--muted);
  font-size: 0.85rem;
}

.total strong {
  color: var(--text);
  font-variant-numeric: tabular-nums;
}

.modal-actions {
  justify-content: flex-start;
  margin-top: 4px;
}

@media (max-width: 760px) {
  .period-controls {
    grid-template-columns: 1fr;
  }

  .document-fields {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 620px) {
  .document-modal-backdrop,
  .service-modal-backdrop {
    align-items: flex-start;
    padding: 10px;
  }

  .catalog-toolbar,
  .form-footer {
    align-items: flex-start;
    flex-direction: column;
  }

  .catalog-toolbar .actions,
  .form-footer .actions {
    align-self: flex-end;
  }
}
</style>
