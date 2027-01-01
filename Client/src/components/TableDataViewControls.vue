<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'

const props = defineProps({
  controller: {
    type: Object,
    required: true,
  },
})

const columnButton = ref(null)
const columnPanel = ref(null)
const columnMenuOpen = ref(false)
const { panelStyle, schedulePosition } = useFixedDropdownPanel({
  root: columnButton,
  panel: columnPanel,
  open: columnMenuOpen,
  minWidth: 240,
  maxHeight: 380,
})

const density = computed(() => props.controller.getDensity())
const pinned = computed(() => props.controller.getPinned())
const columns = computed(() => props.controller.getColumns())
const hiddenColumns = computed(() => props.controller.getHiddenColumns())
const hiddenSet = computed(() => new Set(hiddenColumns.value))
const densityTitle = computed(() =>
  density.value === 'compact'
    ? 'Включить обычную плотность строк'
    : 'Включить компактную плотность строк',
)
const pinTitle = computed(() =>
  pinned.value
    ? 'Открепить заголовок и первую колонку'
    : 'Закрепить заголовок и первую колонку',
)
const columnButtonTitle = computed(() =>
  columnMenuOpen.value
    ? 'Закрыть настройки столбцов'
    : 'Настроить видимые столбцы',
)

function toggleDensity() {
  props.controller.toggleDensity()
}

function togglePinned() {
  props.controller.togglePinned()
}

function toggleColumnMenu() {
  columnMenuOpen.value = !columnMenuOpen.value
  if (columnMenuOpen.value) schedulePosition()
}

function closeColumnMenu() {
  columnMenuOpen.value = false
}

function canHideColumn(column) {
  return props.controller.canToggleColumn(column)
}

function toggleColumn(column) {
  props.controller.toggleColumn(column)
}

function showAllColumns() {
  props.controller.showAllColumns()
}

function exportVisibleRows() {
  props.controller.exportVisibleRows()
}

function closeOnOutsideClick(event) {
  if (
    columnMenuOpen.value
    && !columnButton.value?.contains(event.target)
    && !columnPanel.value?.contains(event.target)
  ) {
    closeColumnMenu()
  }
}

function onKeydown(event) {
  if (event.key === 'Escape') closeColumnMenu()
}

watch(
  () => props.controller,
  () => closeColumnMenu(),
)

onMounted(() => {
  document.addEventListener('pointerdown', closeOnOutsideClick)
  document.addEventListener('keydown', onKeydown)
})

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', closeOnOutsideClick)
  document.removeEventListener('keydown', onKeydown)
})
</script>

<template>
  <div class="table-view-controls">
    <button
      class="icon-button"
      :class="{ primary: density === 'compact' }"
      type="button"
      :title="densityTitle"
      :aria-label="densityTitle"
      @click="toggleDensity"
    >
      <i class="fi fi-rr-table-rows" aria-hidden="true"></i>
    </button>

    <button
      class="icon-button"
      :class="{ primary: pinned }"
      type="button"
      :title="pinTitle"
      :aria-label="pinTitle"
      @click="togglePinned"
    >
      <i class="fi fi-rr-thumbtack" aria-hidden="true"></i>
    </button>

    <button
      ref="columnButton"
      class="icon-button"
      :class="{ primary: columnMenuOpen }"
      type="button"
      :title="columnButtonTitle"
      :aria-label="columnButtonTitle"
      :aria-expanded="columnMenuOpen"
      @click="toggleColumnMenu"
    >
      <i class="fi fi-rr-table-columns" aria-hidden="true"></i>
    </button>

    <button
      class="icon-button"
      type="button"
      title="Экспортировать видимые строки в CSV"
      aria-label="Экспортировать видимые строки в CSV"
      @click="exportVisibleRows"
    >
      <i class="fi fi-rr-download" aria-hidden="true"></i>
    </button>

    <Teleport to="body">
      <Transition name="table-view-columns">
        <div
          v-if="columnMenuOpen"
          ref="columnPanel"
          class="table-view-column-panel"
          :style="panelStyle"
          role="dialog"
          aria-label="Видимые столбцы"
        >
          <div class="table-view-column-header">
            <strong>Видимые столбцы</strong>
            <button
              v-if="hiddenColumns.length"
              class="table-view-link-button"
              type="button"
              @click="showAllColumns"
            >
              Показать все
            </button>
          </div>
          <label
            v-for="column in columns"
            :key="column.key"
            class="table-view-column-option"
            :class="{ disabled: !canHideColumn(column) }"
          >
            <input
              type="checkbox"
              :checked="!hiddenSet.has(column.key)"
              :disabled="!canHideColumn(column)"
              @change="toggleColumn(column)"
            />
            <span>{{ column.label }}</span>
          </label>
        </div>
      </Transition>
    </Teleport>
  </div>
</template>

<style scoped>
.table-view-controls {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex: 0 0 auto;
}
</style>

<style>
.table-view-column-panel {
  position: fixed;
  z-index: 1300;
  display: flex;
  flex-direction: column;
  gap: 3px;
  padding: 9px;
  overflow-y: auto;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  background: #ffffff;
  box-shadow: 0 14px 32px rgba(15, 23, 42, 0.18);
}

.table-view-column-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 2px 4px 7px;
  border-bottom: 1px solid #e2e8f0;
  color: #334155;
  font-size: 0.8rem;
}

.table-view-link-button {
  padding: 0;
  border: 0;
  background: transparent;
  color: #1d4ed8;
  font-size: 0.72rem;
  font-weight: 600;
}

.table-view-link-button:hover {
  text-decoration: underline;
}

.table-view-column-option {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  padding: 6px 4px;
  border-radius: 5px;
  color: #334155;
  font-size: 0.78rem;
  line-height: 1.35;
  cursor: pointer;
}

.table-view-column-option:hover {
  background: #f1f5f9;
}

.table-view-column-option.disabled {
  opacity: 0.55;
  cursor: default;
}

.table-view-column-option input {
  width: 15px;
  height: 15px;
  margin: 1px 0 0;
  accent-color: #2563eb;
}

.table-view-columns-enter-active,
.table-view-columns-leave-active {
  transition: opacity 0.12s ease, transform 0.12s ease;
}

.table-view-columns-enter-from,
.table-view-columns-leave-to {
  opacity: 0;
  transform: translateY(-3px);
}
</style>
