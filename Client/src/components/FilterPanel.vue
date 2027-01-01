<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import TableDataViewControls from './TableDataViewControls.vue'
import TableSearchInput from './TableSearchInput.vue'
import {
  getTableToolsController,
  registerTableToolsHost,
  unregisterTableToolsHost,
} from '../settings/tableToolsRegistry'

const props = defineProps({
  defaultOpen: {
    type: Boolean,
    default: false,
  },
  summary: {
    type: [String, Array],
    default: '',
  },
  tableId: {
    type: String,
    default: '',
  },
})

const open = ref(props.defaultOpen)
const panelId = `filter-panel-${Math.random().toString(36).slice(2)}`
const tableToolsController = computed(() => {
  const controller = getTableToolsController(props.tableId)
  return controller?.isReady() ? controller : null
})
const buttonTitle = computed(() => {
  if (!tableToolsController.value) {
    return open.value ? 'Скрыть фильтры' : 'Показать фильтры'
  }
  return open.value
    ? 'Скрыть фильтры и настройки таблицы'
    : 'Показать фильтры и настройки таблицы'
})
const tableSearchQuery = computed(
  () => tableToolsController.value?.getQuery()?.trim() || '',
)
const tableSearchFilteredRows = computed(
  () => tableToolsController.value?.getFilteredRows() ?? 0,
)
const tableSearchTotalRows = computed(
  () => tableToolsController.value?.getTotalRows() ?? 0,
)
const summaryItems = computed(() => {
  const items = (Array.isArray(props.summary) ? props.summary : [props.summary])
    .map((item) => String(item || '').trim())
    .filter(Boolean)
  if (tableSearchQuery.value) {
    const query = tableSearchQuery.value
    items.push(`Поиск: ${query.length > 32 ? `${query.slice(0, 31)}…` : query}`)
  }
  return items
})

function setTableToolsQuery(value) {
  tableToolsController.value?.setQuery(value)
}

onMounted(() => registerTableToolsHost(props.tableId))
watch(
  () => props.tableId,
  (nextTableId, previousTableId) => {
    unregisterTableToolsHost(previousTableId)
    registerTableToolsHost(nextTableId)
  },
)
onBeforeUnmount(() => unregisterTableToolsHost(props.tableId))
</script>

<template>
  <section class="filter-section">
    <div class="filter-toggle-row">
      <div
        v-if="summaryItems.length"
        class="filter-summary"
        aria-live="polite"
        aria-label="Текущие значения фильтров"
      >
        <span
          v-for="item in summaryItems"
          :key="item"
          class="filter-summary-item"
        >
          {{ item }}
        </span>
      </div>
      <div class="filter-toggle-actions">
        <button
          class="icon-button filter-toggle"
          :class="{ primary: open || tableSearchQuery }"
          type="button"
          :title="buttonTitle"
          :aria-label="buttonTitle"
          :aria-expanded="open"
          :aria-controls="panelId"
          @click="open = !open"
        >
          <i class="fi fi-rr-filter" aria-hidden="true"></i>
        </button>
      </div>
    </div>

    <Transition name="filter-panel">
      <div v-if="open" :id="panelId" class="card filter-panel">
        <div v-if="tableToolsController" class="filter-table-search">
          <TableSearchInput
            :model-value="tableSearchQuery"
            :filtered-rows="tableSearchFilteredRows"
            :total-rows="tableSearchTotalRows"
            @update:model-value="setTableToolsQuery"
          />
          <TableDataViewControls :controller="tableToolsController" />
        </div>
        <slot />
      </div>
    </Transition>
  </section>
</template>

<style scoped>
.filter-section {
  margin-bottom: 16px;
}

.filter-toggle-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-height: 30px;
}

.filter-summary {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  min-width: 0;
}

.filter-summary-item {
  display: inline-flex;
  align-items: center;
  min-height: 26px;
  padding: 3px 9px;
  border: 1px solid #dbe3ee;
  border-radius: 999px;
  background: #ffffff;
  color: #475569;
  font-size: 0.78rem;
  line-height: 1.25;
}

.filter-toggle-actions {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex: 0 0 auto;
  margin-left: auto;
}

.filter-panel {
  margin-top: 8px;
}

.filter-table-search {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 12px;
  padding-bottom: 12px;
  border-bottom: 1px solid #e2e8f0;
}

.filter-table-search :deep(.table-search-input) {
  flex: 1;
  min-width: 0;
}

@media (max-width: 760px) {
  .filter-table-search {
    align-items: stretch;
    flex-direction: column;
  }
}

.filter-panel-enter-active,
.filter-panel-leave-active {
  transition: opacity 0.16s ease, transform 0.16s ease;
}

.filter-panel-enter-from,
.filter-panel-leave-to {
  opacity: 0;
  transform: translateY(-4px);
}
</style>
