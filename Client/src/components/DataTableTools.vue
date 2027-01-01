<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import TableDataViewControls from './TableDataViewControls.vue'
import TableSearchInput from './TableSearchInput.vue'
import {
  getCachedUserSetting,
  saveUserSetting,
} from '../settings/userSettingsStore'
import {
  hasTableToolsHost,
  registerTableToolsController,
  unregisterTableToolsController,
} from '../settings/tableToolsRegistry'
import { localDateString } from '../utils/period'

const LOCKED_COLUMNS = new Set(['Действия'])
const EXCLUDED_EXPORT_COLUMNS = new Set(['Действия'])
const SETTING_PREFIX = 'table-tools.'

const props = defineProps({
  tableId: {
    type: String,
    required: true,
  },
  exportName: {
    type: String,
    default: 'Таблица',
  },
})

const root = ref(null)
const columns = ref([])
const hiddenColumns = ref([])
const density = ref('comfortable')
const pinned = ref(false)
const searchQuery = ref('')
const tableReady = ref(false)
const totalRows = ref(0)
const filteredRows = ref(0)
const tableToolsController = ref(null)

let tableElement = null
let tableHost = null
let toolHost = null
let observer = null
let refreshFrame = null
let saveQueue = Promise.resolve()
let registeredToolsController = null

const hiddenSet = computed(() => new Set(hiddenColumns.value))
const toolsHosted = computed(() => hasTableToolsHost(props.tableId))
const inlineToolsVisible = computed(
  () => tableReady.value && !toolsHosted.value,
)
const visibleDataColumnCount = computed(
  () =>
    columns.value.filter(
      (column) => !column.locked && !hiddenSet.value.has(column.key),
    ).length,
)

function normalizeText(value) {
  return String(value || '').replace(/\s+/g, ' ').trim()
}

function getHeaderCells(table = tableElement) {
  if (!table?.tHead) return []
  return Array.from(table.tHead.rows[0]?.cells || [])
}

function readColumns() {
  const occurrences = new Map()
  const nextColumns = getHeaderCells().map((cell, index) => {
    const label = normalizeText(cell.textContent) || `Столбец ${index + 1}`
    const occurrence = (occurrences.get(label) || 0) + 1
    occurrences.set(label, occurrence)
    const key = occurrence === 1 ? label : `${label} (${occurrence})`
    return {
      key,
      label,
      index,
      locked: LOCKED_COLUMNS.has(label),
    }
  })
  columns.value = nextColumns

  const validKeys = new Set(nextColumns.map((column) => column.key))
  hiddenColumns.value = hiddenColumns.value.filter(
    (key) => validKeys.has(key) && !LOCKED_COLUMNS.has(key),
  )
}

function findTable() {
  if (!toolHost) return null
  return Array.from(toolHost.querySelectorAll('table')).find(
    (table) => table.tHead && table.tBodies.length,
  ) || null
}

function rowsOf(table = tableElement) {
  if (!table) return []
  return Array.from(table.tBodies).flatMap((body) => Array.from(body.rows))
}

function applyHostClasses() {
  if (!tableHost) return
  tableHost.classList.toggle('data-table-compact', density.value === 'compact')
  tableHost.classList.toggle('data-table-pinned', pinned.value)
}

function clearHostClasses() {
  if (!tableHost) return
  tableHost.classList.remove('data-table-compact', 'data-table-pinned')
}

function applyTableState() {
  if (!tableElement) {
    tableReady.value = false
    totalRows.value = 0
    filteredRows.value = 0
    return
  }

  tableReady.value = true
  readColumns()
  applyHostClasses()

  const hidden = hiddenSet.value
  const headerCells = getHeaderCells()
  let firstVisibleHeader = true
  headerCells.forEach((cell, index) => {
    const column = columns.value[index]
    const columnHidden = column && hidden.has(column.key)
    cell.style.display = columnHidden ? 'none' : ''
    cell.classList.toggle('data-table-first-visible', !columnHidden && firstVisibleHeader)
    if (!columnHidden) firstVisibleHeader = false
  })

  const tokens = searchQuery.value
    .trim()
    .toLocaleLowerCase('ru-RU')
    .split(/\s+/)
    .filter(Boolean)
  const rows = rowsOf()
  let visibleRows = 0

  for (const row of rows) {
    const cells = Array.from(row.cells)
    let firstVisibleCell = true
    cells.forEach((cell, index) => {
      const column = columns.value[index]
      const columnHidden = column && hidden.has(column.key)
      cell.style.display = columnHidden ? 'none' : ''
      cell.classList.toggle('data-table-first-visible', !columnHidden && firstVisibleCell)
      if (!columnHidden) firstVisibleCell = false
    })

    const visibleText = cells
      .filter((_, index) => {
        const column = columns.value[index]
        return !column || !hidden.has(column.key)
      })
      .map((cell) => normalizeText(cell.textContent))
      .join(' ')
      .toLocaleLowerCase('ru-RU')
    const matches = tokens.every((token) => visibleText.includes(token))
    row.style.display = matches ? '' : 'none'
    if (matches) visibleRows += 1
  }

  totalRows.value = rows.length
  filteredRows.value = visibleRows
}

function refreshFromDom() {
  const nextTable = findTable()
  if (nextTable !== tableElement) {
    if (tableElement) clearHostClasses()
    tableElement = nextTable
    tableHost = nextTable?.closest('.table-wrap')
      || nextTable?.parentElement
      || null
  }
  applyTableState()
}

function scheduleRefresh() {
  if (refreshFrame !== null) return
  refreshFrame = window.requestAnimationFrame(() => {
    refreshFrame = null
    refreshFromDom()
  })
}

function loadSettings() {
  const saved = getCachedUserSetting(`${SETTING_PREFIX}${props.tableId}`)
  hiddenColumns.value = Array.isArray(saved?.hiddenColumns)
    ? saved.hiddenColumns.map(String)
    : []
  density.value = saved?.density === 'compact' ? 'compact' : 'comfortable'
  pinned.value = Boolean(saved?.pinned)
  searchQuery.value = ''
  applyTableState()
}

function persistSettings() {
  const settingKey = `${SETTING_PREFIX}${props.tableId}`
  const value = {
    hiddenColumns: [...hiddenColumns.value],
    density: density.value,
    pinned: pinned.value,
  }
  saveQueue = saveQueue
    .catch(() => {})
    .then(() => saveUserSetting(settingKey, value))
  void saveQueue.catch(() => {
    // Table tools remain usable if settings cannot be saved.
  })
}

function toggleDensity() {
  density.value = density.value === 'compact' ? 'comfortable' : 'compact'
  applyHostClasses()
  persistSettings()
}

function togglePinned() {
  pinned.value = !pinned.value
  applyHostClasses()
  persistSettings()
}

function canHideColumn(column) {
  if (column.locked) return false
  if (hiddenSet.value.has(column.key)) return true
  return visibleDataColumnCount.value > 1
}

function toggleColumn(column) {
  if (!canHideColumn(column)) return
  const next = new Set(hiddenColumns.value)
  if (next.has(column.key)) next.delete(column.key)
  else next.add(column.key)
  hiddenColumns.value = [...next]
  applyTableState()
  persistSettings()
}

function showAllColumns() {
  if (!hiddenColumns.value.length) return
  hiddenColumns.value = []
  applyTableState()
  persistSettings()
}

function setSearchQuery(value) {
  searchQuery.value = String(value || '')
  applyTableState()
}

function clearSearch() {
  setSearchQuery('')
}

function normalizedCellText(cell) {
  return String(cell.innerText || cell.textContent || '')
    .split(/\r?\n/)
    .map(normalizeText)
    .filter(Boolean)
    .join(' | ')
}

function csvCell(value) {
  const text = String(value || '')
  return `"${text.replace(/"/g, '""')}"`
}

function exportVisibleRows() {
  if (!tableElement) return
  const hidden = hiddenSet.value
  const exportColumns = columns.value.filter(
    (column) =>
      !hidden.has(column.key) && !EXCLUDED_EXPORT_COLUMNS.has(column.label),
  )
  if (!exportColumns.length) return

  const lines = [exportColumns.map((column) => csvCell(column.label)).join(';')]
  for (const row of rowsOf()) {
    if (row.style.display === 'none') continue
    const cells = Array.from(row.cells)
    lines.push(
      exportColumns
        .map((column) => csvCell(normalizedCellText(cells[column.index])))
        .join(';'),
    )
  }

  const safeName = props.exportName
    .replace(/[\\/:*?"<>|]+/g, '-')
    .trim() || 'table'
  const blob = new Blob([`\uFEFF${lines.join('\r\n')}`], {
    type: 'text/csv;charset=utf-8',
  })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = `${safeName}-${localDateString()}.csv`
  document.body.appendChild(link)
  link.click()
  link.remove()
  window.setTimeout(() => URL.revokeObjectURL(url), 0)
}

function registerToolsController() {
  if (registeredToolsController) {
    unregisterTableToolsController(registeredToolsController.tableId)
  }
  const controller = {
    tableId: props.tableId,
    isReady: () => tableReady.value,
    getQuery: () => searchQuery.value,
    setQuery: setSearchQuery,
    getFilteredRows: () => filteredRows.value,
    getTotalRows: () => totalRows.value,
    getDensity: () => density.value,
    toggleDensity,
    getPinned: () => pinned.value,
    togglePinned,
    getColumns: () => columns.value,
    getHiddenColumns: () => hiddenColumns.value,
    canToggleColumn: canHideColumn,
    toggleColumn,
    showAllColumns,
    exportVisibleRows,
  }
  registeredToolsController = controller
  registerTableToolsController(controller)
  tableToolsController.value = controller
}

function unregisterToolsController() {
  if (!registeredToolsController) return
  unregisterTableToolsController(registeredToolsController.tableId)
  registeredToolsController = null
  tableToolsController.value = null
}

watch(
  () => props.tableId,
  () => {
    registerToolsController()
    loadSettings()
    nextTick(refreshFromDom)
  },
)

onMounted(() => {
  toolHost = root.value?.parentElement || null
  registerToolsController()
  loadSettings()
  refreshFromDom()
  if (toolHost) {
    observer = new MutationObserver((mutations) => {
      const onlyToolbarMutations = mutations.every((mutation) =>
        root.value?.contains(mutation.target),
      )
      if (!onlyToolbarMutations) scheduleRefresh()
    })
    observer.observe(toolHost, {
      childList: true,
      characterData: true,
      subtree: true,
    })
  }
})

onBeforeUnmount(() => {
  observer?.disconnect()
  unregisterToolsController()
  if (refreshFrame !== null) window.cancelAnimationFrame(refreshFrame)
  clearHostClasses()
})
</script>

<template>
  <div
    ref="root"
    class="data-table-tools"
    :class="{ 'is-hidden': !tableReady || toolsHosted }"
  >
    <TableSearchInput
      v-if="inlineToolsVisible"
      class="data-table-search-input"
      :model-value="searchQuery"
      :filtered-rows="filteredRows"
      :total-rows="totalRows"
      @update:model-value="setSearchQuery"
    />
    <TableDataViewControls
      v-if="inlineToolsVisible && tableToolsController"
      :controller="tableToolsController"
    />
  </div>

  <p v-if="tableReady && totalRows && !filteredRows" class="data-table-no-results">
    По заданному запросу строки не найдены.
  </p>
</template>

<style scoped>
.data-table-tools {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 48px;
  padding: 8px 12px;
  border-bottom: 1px solid #e2e8f0;
  background: #fbfcfe;
}

.data-table-tools.is-hidden {
  display: none;
}

.data-table-search-input {
  flex: 0 1 340px;
  max-width: 340px;
}

@media (max-width: 720px) {
  .data-table-tools {
    align-items: stretch;
    flex-wrap: wrap;
  }

  .data-table-search-input {
    flex: 1 1 220px;
    max-width: none;
  }

}
</style>

<style>
.data-table-no-results {
  margin: 0;
  padding: 18px 12px;
  color: #64748b;
  font-size: 0.82rem;
  text-align: center;
}

.data-table-compact :is(th, td) {
  padding-top: 6px;
  padding-bottom: 6px;
}

.data-table-compact :is(td) {
  font-size: 0.86rem;
}

.data-table-pinned {
  max-height: calc(100vh - 230px);
  overflow: auto !important;
}

.data-table-pinned thead th {
  position: sticky;
  top: 0;
  z-index: 3;
  background: #ffffff;
  box-shadow: inset 0 -1px 0 #dbe3ee;
}

.data-table-pinned tbody td.data-table-first-visible {
  position: sticky;
  left: 0;
  z-index: 1;
  background: #ffffff;
  box-shadow: 6px 0 8px -8px rgba(15, 23, 42, 0.35);
}

.data-table-pinned tbody tr.group-row td.data-table-first-visible {
  background: #f8fafc;
}

.data-table-pinned thead th.data-table-first-visible {
  left: 0;
  z-index: 4;
  box-shadow:
    inset 0 -1px 0 #dbe3ee,
    6px 0 8px -8px rgba(15, 23, 42, 0.35);
}
</style>
