<script setup>
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import ConfirmDialog from '../components/ConfirmDialog.vue'
import DocumentEditorTabs from '../components/DocumentEditorTabs.vue'
import FilterPanel from '../components/FilterPanel.vue'
import PageHeader from '../components/PageHeader.vue'
import PeriodRangePicker from '../components/PeriodRangePicker.vue'
import { serviceCostCalculationsApi } from '../api/serviceCostCalculations'
import { uiWorkspacesApi } from '../api/uiWorkspaces'
import { useServerPagination } from '../composables/useServerPagination'
import { createPeriod, formatPeriodSummary, periodQuery } from '../utils/period'
import { refreshBackgroundTasks } from '../settings/backgroundTasksStore'
import {
  acceptWorkspacePeriod,
  hasGlobalPeriod,
  setGlobalPeriod,
  useGlobalPeriod,
} from '../settings/periodFilterStore'

const HierarchyGraph = defineAsyncComponent(
  () => import('../components/HierarchyGraph.vue'),
)
const route = useRoute()
const router = useRouter()
const STAGE_ORDER = ['prepare', 'hierarchy', 'calculation', 'register']

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const stageDateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
})

function formatPeriod(value) {
  const [year, month] = value.split('-').map(Number)
  return periodFormatter.format(new Date(year, month - 1, 1))
}

function formatStageDate(value) {
  return value ? stageDateFormatter.format(new Date(value)) : '—'
}

function stageStatusClass(statusId) {
  if (statusId === 2) return 'status-processed'
  if (statusId === 3) return 'stage-failed'
  return 'status-progress'
}

function statusClass(name) {
  if (name === 'В обработке') return 'status-progress'
  if (name === 'Обработан') return 'status-processed'
  return 'status-new'
}

const selectedPeriod = useGlobalPeriod()
const { pagination, applyPagination, resetPagination } = useServerPagination()
const filterSummary = computed(() => [formatPeriodSummary(selectedPeriod.value)])
const calculationDocuments = ref([])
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
  statusName: '',
  stages: [],
})
let formRequestId = 0
let processingPollTimer = null
const showConfirmation = ref(false)
const confirmationTitle = ref('')
const confirmationMessage = ref('')
const confirmationLabel = ref('Подтвердить')
let confirmationResolver = null
const showHierarchy = ref(false)
const hierarchyLoading = ref(false)
const hierarchyError = ref('')
const hierarchyDocumentNumber = ref('')
const hierarchy = reactive({ nodes: [], edges: [] })

function askConfirmation({ title, message, confirmLabel = 'Подтвердить' }) {
  confirmationTitle.value = title
  confirmationMessage.value = message
  confirmationLabel.value = confirmLabel
  showConfirmation.value = true
  return new Promise((resolve) => {
    confirmationResolver = resolve
  })
}

function resolveConfirmation(confirmed) {
  showConfirmation.value = false
  const resolve = confirmationResolver
  confirmationResolver = null
  resolve?.(confirmed)
}

const periodStartDocument = computed(() =>
  calculationDocuments.value.find(
    (document) => document.periodMonth.slice(0, 7) === selectedPeriod.value.from,
  ),
)
const createActionTitle = computed(() =>
  periodStartDocument.value
    ? 'Документ за первый месяц периода уже создан'
    : 'Сформировать расчёт стоимости услуг',
)
const hasProcessingDocuments = computed(() =>
  calculationDocuments.value.some((document) => document.statusName === 'В обработке'),
)
const formIsProcessing = computed(() => form.statusName === 'В обработке')
const formIsProcessed = computed(() => form.statusName === 'Обработан')
const stageLogGroups = computed(() => {
  const groups = new Map()
  for (const stage of form.stages) {
    const key = stage.commandId || `legacy-${stage.id}`
    if (!groups.has(key)) groups.set(key, [])
    groups.get(key).push(stage)
  }

  const runs = [...groups.entries()]
    .map(([commandId, stages]) => {
      const orderedStages = [...stages].sort((left, right) => {
        const leftIndex = STAGE_ORDER.indexOf(left.stageCode)
        const rightIndex = STAGE_ORDER.indexOf(right.stageCode)
        return leftIndex - rightIndex || left.id - right.id
      })
      const timestamps = orderedStages
        .map((stage) => new Date(stage.startedAtUtc).getTime())
        .filter(Number.isFinite)
      const startedAtUtc = new Date(
        timestamps.length ? Math.min(...timestamps) : Date.now(),
      ).toISOString()
      const statusId = orderedStages.some((stage) => stage.statusId === 1)
        ? 1
        : orderedStages.some((stage) => stage.statusId === 3)
          ? 3
          : 2
      const statusName =
        statusId === 1 ? 'Выполняется' : statusId === 3 ? 'Ошибка' : 'Завершён'
      return { commandId, startedAtUtc, statusId, statusName, stages: orderedStages }
    })
    .sort((left, right) => new Date(right.startedAtUtc) - new Date(left.startedAtUtc))

  return runs.map((run, index) => ({
    ...run,
    number: runs.length - index,
  }))
})
function processActionTitle(document) {
  return document.statusName === 'В обработке'
    ? 'Обработка уже запущена'
    : 'Запустить обработку'
}
async function initialize() {
  loading.value = true
  error.value = ''
  try {
    await loadWorkspace(true)
    scheduleProcessingPolling()
  } catch (e) {
    error.value = e.message
  } finally {
    loading.value = false
  }
}

async function loadWorkspace(resolveLatest = false) {
  const hadPeriod = hasGlobalPeriod()
  const { from, to } = periodQuery(selectedPeriod.value)
  const workspace = await uiWorkspacesApi.getServiceCostCalculations(
    null,
    null,
    from,
    to,
    pagination.page,
    pagination.pageSize,
  )
  if (!hadPeriod) acceptWorkspacePeriod(workspace)
  applyPagination(workspace.pagination)
  calculationDocuments.value = workspace.documents?.length
    ? workspace.documents
    : workspace.document
      ? [workspace.document]
      : []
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

function reloadFromFirstPage() {
  resetPagination()
  return reloadWorkspace()
}

function changePage(page) {
  pagination.page = page
  return reloadWorkspace()
}

function openCreate() {
  if (periodStartDocument.value) return
  return openForm(null, `${selectedPeriod.value.from}-01`)
}

function openEdit(document) {
  return openForm(document.id)
}

async function openForm(documentId, periodMonth = null) {
  const requestId = ++formRequestId
  editingId.value = documentId
  editingNumber.value = ''
  form.statusName = ''
  form.stages = []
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
    form.statusName = data.statusName
    form.stages = data.executionStages ?? []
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
  form.statusName = ''
  form.stages = []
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
    const month = saved.periodMonth.slice(0, 7)
    setGlobalPeriod({ from: month, to: month })
    closeForm()
    await reloadWorkspace()
  } catch (e) {
    formError.value = e.message
  } finally {
    forming.value = false
  }
}

async function remove(document) {
  const removesRegisterEntries = document.statusName === 'Обработан'
  const confirmed = await askConfirmation({
    title: 'Удалить документ?',
    message: removesRegisterEntries
      ? `Документ ${document.documentNumber} и его записи в регистре доходов и расходов будут удалены.`
      : `Документ ${document.documentNumber} будет удалён.`,
    confirmLabel: 'Удалить',
  })
  if (!confirmed) return

  error.value = ''
  try {
    await serviceCostCalculationsApi.remove(document.id)
    await reloadWorkspace()
    void refreshBackgroundTasks()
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
    void refreshBackgroundTasks()
  } catch (e) {
    if (showForm.value) formError.value = e.message
    else error.value = e.message
    await reloadWorkspace()
  }
}

async function cancelProcessing(documentId) {
  const confirmed = await askConfirmation({
    title: 'Отменить обработку?',
    message:
      'Документ вернётся в статус «Новый», а его записи будут удалены из регистра доходов и расходов.',
    confirmLabel: 'Отменить обработку',
  })
  if (!confirmed) return

  error.value = ''
  if (showForm.value) formError.value = ''
  try {
    const result = await serviceCostCalculationsApi.cancelProcessing(documentId)
    if (showForm.value && String(editingId.value) === String(documentId)) {
      form.statusName = result.statusName
    }
    await reloadWorkspace()
    void refreshBackgroundTasks()
  } catch (e) {
    if (showForm.value) formError.value = e.message
    else error.value = e.message
    await reloadWorkspace()
  }
}

async function openHierarchy(document) {
  hierarchyDocumentNumber.value = document.documentNumber || ''
  hierarchyError.value = ''
  hierarchy.nodes = []
  hierarchy.edges = []
  showHierarchy.value = true
  hierarchyLoading.value = true
  try {
    const data = await serviceCostCalculationsApi.getHierarchy(document.id)
    hierarchy.nodes = data.nodes
    hierarchy.edges = data.edges
  } catch (e) {
    hierarchyError.value = e.message
  } finally {
    hierarchyLoading.value = false
  }
}

function closeHierarchy() {
  showHierarchy.value = false
  hierarchyError.value = ''
}

function stopProcessingPolling() {
  if (processingPollTimer !== null) {
    clearTimeout(processingPollTimer)
    processingPollTimer = null
  }
}

function scheduleProcessingPolling() {
  stopProcessingPolling()
  if (!hasProcessingDocuments.value) return
  processingPollTimer = setTimeout(refreshProcessingState, 2000)
}

async function openDocumentFromRoute() {
  const documentId = route.query.documentId
  if (!documentId) return

  await openForm(documentId)
  const month = form.periodMonth
  if (month) {
    setGlobalPeriod(createPeriod(month))
    await reloadWorkspace()
  }
  await router.replace({ path: route.path, query: {} })
}

async function refreshProcessingState() {
  processingPollTimer = null
  try {
    await loadWorkspace()
    if (showForm.value && editingId.value !== null) {
      const data = await uiWorkspacesApi.getServiceCostCalculationForm(editingId.value)
      if (data) {
        form.statusName = data.statusName
        form.stages = data.executionStages ?? []
      }
    }
  } catch (e) {
    error.value = e.message
  }
  scheduleProcessingPolling()
}

onMounted(async () => {
  await initialize()
  await openDocumentFromRoute()
})
watch(
  () => route.query.documentId,
  (documentId) => {
    if (documentId) void openDocumentFromRoute()
  },
)
onBeforeUnmount(stopProcessingPolling)
</script>

<template>
  <div>
    <PageHeader
      title="Расчёт стоимости услуг"
      description="Документ формируется один раз за календарный месяц. Он содержит только параметры расчёта и статус; результаты записываются в регистр доходов и расходов."
    >
      <template #actions>
        <button
          class="icon-button page-action primary"
          type="button"
          :title="createActionTitle"
          :aria-label="createActionTitle"
          :disabled="loading || Boolean(periodStartDocument)"
          @click="openCreate"
        >
          <i class="fi fi-rr-add" aria-hidden="true"></i>
        </button>
      </template>
    </PageHeader>
    <p v-if="error" class="error">{{ error }}</p>

    <FilterPanel
      :summary="filterSummary"
      table-id="service-cost-calculations"
    >
      <div class="period-controls">
        <div class="form-field">
          <label>Период расчёта</label>
          <PeriodRangePicker
            id-prefix="cost-calculation-period"
            v-model="selectedPeriod"
            @change="reloadFromFirstPage"
          />
        </div>
      </div>
    </FilterPanel>

    <div class="card table-card">
      <DataTableTools
        table-id="service-cost-calculations"
        export-name="Расчёт стоимости услуг"
      />
      <p v-if="loading" class="muted">Загрузка…</p>
      <table v-else-if="calculationDocuments.length">
        <thead>
          <tr>
            <th>Документ</th>
            <th>Месяц</th>
            <th>Статус</th>
            <th class="action-column">Действия</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="document in calculationDocuments"
            :key="document.id"
            class="editable-row"
            @dblclick="openEdit(document)"
          >
            <td class="nowrap">{{ document.documentNumber }}</td>
            <td class="nowrap period-cell">
              {{ formatPeriod(document.periodMonth) }}
            </td>
            <td>
              <span
                class="status-badge"
                :class="statusClass(document.statusName)"
              >
                {{ document.statusName }}
              </span>
            </td>
            <td>
              <div class="actions" @dblclick.stop>
                <button
                  class="icon-button primary"
                  type="button"
                  :title="processActionTitle(document)"
                  :aria-label="processActionTitle(document)"
                  :disabled="document.statusName === 'В обработке'"
                  @click="startProcessing(document.id)"
                >
                  <i class="fi fi-rr-play" aria-hidden="true"></i>
                </button>
                <button
                  v-if="document.statusName === 'Обработан'"
                  class="icon-button"
                  type="button"
                  title="Показать иерархию распределения"
                  aria-label="Показать иерархию распределения"
                  @click="openHierarchy(document)"
                >
                  <i class="fi fi-rr-sitemap" aria-hidden="true"></i>
                </button>
                <button
                  v-if="document.statusName === 'Обработан'"
                  class="icon-button danger"
                  type="button"
                  title="Отменить обработку"
                  aria-label="Отменить обработку"
                  @click="cancelProcessing(document.id)"
                >
                  <i class="fi fi-rr-rotate-left" aria-hidden="true"></i>
                </button>
                <button
                  class="icon-button"
                  type="button"
                  title="Открыть документ"
                  aria-label="Открыть документ"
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
      <p v-else class="muted">За выбранный период документы не сформированы.</p>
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
                v-if="editingId !== null && formIsProcessed"
                class="icon-button"
                type="button"
                title="Показать иерархию распределения"
                aria-label="Показать иерархию распределения"
                @click="openHierarchy({ id: editingId, documentNumber: editingNumber })"
              >
                <i class="fi fi-rr-sitemap" aria-hidden="true"></i>
              </button>
                <button
                  v-if="formIsProcessed"
                  class="icon-button danger"
                  type="button"
                  title="Отменить обработку"
                  aria-label="Отменить обработку"
                  :disabled="formLoading"
                  @click="cancelProcessing(editingId)"
                >
                  <i class="fi fi-rr-rotate-left" aria-hidden="true"></i>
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
              extra-tab-label="Журнал расчёта"
            >
              <div class="document-fields">
                <div class="form-field">
                  <label for="cost-calculation-form-month">Календарный месяц</label>
                  <input
                    id="cost-calculation-form-month"
                    v-model="form.periodMonth"
                    type="month"
                    required
                    :disabled="formIsProcessing || formIsProcessed"
                  />
                </div>
              </div>

              <div class="form-footer">
                <span class="muted form-hint">
                  Результаты расчёта сохраняются только в регистре доходов и расходов.
                </span>
                <div class="actions">
                  <button
                    type="submit"
                    class="primary"
                    :disabled="forming || formIsProcessing || formIsProcessed"
                  >
                    {{
                      forming
                        ? 'Формирование…'
                        : editingId === null
                          ? 'Сформировать'
                          : 'Сохранить'
                    }}
                  </button>
                  <button type="button" :disabled="forming" @click="closeForm">Отмена</button>
                </div>
              </div>

              <template #extra>
                <div v-if="stageLogGroups.length" class="stage-log">
                  <article
                    v-for="run in stageLogGroups"
                    :key="run.commandId"
                    class="stage-run"
                  >
                    <header class="stage-run-header">
                      <div class="stage-run-title">
                        <strong>Запуск {{ run.number }}</strong>
                        <span>{{ formatStageDate(run.startedAtUtc) }}</span>
                      </div>
                      <span
                        class="status-badge"
                        :class="stageStatusClass(run.statusId)"
                      >
                        {{ run.statusName }}
                      </span>
                    </header>
                    <div class="stage-run-body">
                      <table>
                        <thead>
                          <tr>
                            <th>Этап</th>
                            <th>Статус</th>
                            <th>Начало</th>
                            <th>Завершение</th>
                            <th class="attempts-cell">Попытки</th>
                            <th>Результат</th>
                          </tr>
                        </thead>
                        <tbody>
                          <tr v-for="stage in run.stages" :key="stage.id">
                            <td class="stage-name">{{ stage.stageName }}</td>
                            <td>
                              <span
                                class="status-badge"
                                :class="stageStatusClass(stage.statusId)"
                              >
                                {{ stage.statusName }}
                              </span>
                            </td>
                            <td class="nowrap">{{ formatStageDate(stage.startedAtUtc) }}</td>
                            <td class="nowrap">{{ formatStageDate(stage.completedAtUtc) }}</td>
                            <td class="attempts-cell">{{ stage.attempts }}</td>
                            <td>
                              <div v-if="stage.message">{{ stage.message }}</div>
                              <div v-if="stage.errorMessage" class="stage-error">
                                Ошибка<span v-if="stage.failureCount > 1">
                                  ({{ stage.failureCount }} раз)</span>: {{ stage.errorMessage }}
                              </div>
                            </td>
                          </tr>
                        </tbody>
                      </table>
                    </div>
                  </article>
                </div>
                <p v-else class="muted stage-log-empty">
                  Для документа ещё нет записей о выполнении этапов расчёта.
                </p>
              </template>
            </DocumentEditorTabs>
          </form>
        </div>
      </div>
    </Teleport>

    <Teleport to="body">
      <div
        v-if="showHierarchy"
        class="hierarchy-modal-backdrop"
        @click.self="closeHierarchy"
      >
        <div
          v-resize-persist="'service-cost-calculation-hierarchy'"
          class="card document-modal hierarchy-modal resizable-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="service-cost-hierarchy-title"
        >
          <div class="modal-header">
            <h2 id="service-cost-hierarchy-title" class="modal-title">
              Иерархия распределения расходов {{ hierarchyDocumentNumber }}
            </h2>
            <button
              class="icon-button modal-close"
              type="button"
              title="Закрыть"
              aria-label="Закрыть"
              @click="closeHierarchy"
            >
              <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
            </button>
          </div>
          <p v-if="hierarchyLoading" class="muted">Загрузка иерархии…</p>
          <p v-else-if="hierarchyError" class="error">{{ hierarchyError }}</p>
          <HierarchyGraph
            v-else
            :nodes="hierarchy.nodes"
            :edges="hierarchy.edges"
          />
        </div>
      </div>
    </Teleport>

    <ConfirmDialog
      :open="showConfirmation"
      :title="confirmationTitle"
      :message="confirmationMessage"
      :confirm-label="confirmationLabel"
      danger
      @confirm="resolveConfirmation(true)"
      @cancel="resolveConfirmation(false)"
    />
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

.stage-failed {
  background: #fee2e2;
  color: #991b1b;
}

.stage-log {
  display: grid;
  gap: 12px;
}

.stage-run {
  overflow: hidden;
  border: 1px solid var(--border);
  border-radius: 8px;
  background: var(--card);
}

.stage-run-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 9px 12px;
  border-bottom: 1px solid var(--border);
  background: #f8fafc;
}

.stage-run-title {
  display: flex;
  align-items: baseline;
  gap: 10px;
  min-width: 0;
}

.stage-run-title strong {
  font-size: 0.86rem;
}

.stage-run-title span {
  color: var(--muted);
  font-size: 0.74rem;
}

.stage-run-body {
  overflow-x: auto;
}

.stage-log table {
  width: 100%;
  min-width: 760px;
  border-collapse: collapse;
}

.stage-log th,
.stage-log td {
  padding: 8px 10px;
  border-bottom: 1px solid var(--border);
  text-align: left;
  vertical-align: top;
}

.stage-log th {
  color: var(--muted);
  font-size: 0.76rem;
  font-weight: 600;
}

.stage-log td {
  font-size: 0.8rem;
}

.stage-log tr:last-child td {
  border-bottom: 0;
}

.stage-name {
  min-width: 180px;
  font-weight: 600;
}

.attempts-cell {
  text-align: center !important;
  font-variant-numeric: tabular-nums;
}

.stage-error {
  margin-top: 4px;
  padding: 5px 7px;
  border: 1px solid #fecaca;
  border-radius: 5px;
  background: #fef2f2;
  color: #991b1b;
  overflow-wrap: anywhere;
}

.stage-log-empty {
  margin: 0;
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

.hierarchy-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1050;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background: rgba(15, 23, 42, 0.5);
}

.hierarchy-modal {
  width: min(1100px, 100%);
  min-width: min(760px, calc(100vw - 40px));
  max-width: calc(100vw - 40px);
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

.form-footer {
  margin-top: 16px;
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
