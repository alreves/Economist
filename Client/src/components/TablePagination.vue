<script setup>
import { computed } from 'vue'

const props = defineProps({
  pagination: {
    type: Object,
    required: true,
  },
  disabled: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['change'])

const rangeStart = computed(() =>
  props.pagination.totalCount
    ? (props.pagination.page - 1) * props.pagination.pageSize + 1
    : 0,
)
const rangeEnd = computed(() =>
  Math.min(
    props.pagination.page * props.pagination.pageSize,
    props.pagination.totalCount,
  ),
)

function changePage(page) {
  if (props.disabled || page < 1) return
  if (props.pagination.totalPages && page > props.pagination.totalPages) return
  emit('change', page)
}
</script>

<template>
  <nav
    v-if="pagination.totalCount"
    class="table-pagination"
    aria-label="Страницы таблицы"
  >
    <span class="table-pagination-range">
      {{ rangeStart }}–{{ rangeEnd }} из {{ pagination.totalCount }}
    </span>
    <div class="table-pagination-controls">
      <button
        class="icon-button"
        type="button"
        title="Предыдущая страница"
        aria-label="Предыдущая страница"
        :disabled="disabled || !pagination.hasPreviousPage"
        @click="changePage(pagination.page - 1)"
      >
        <i class="fi fi-rr-angle-small-left" aria-hidden="true"></i>
      </button>
      <span class="table-pagination-page">
        {{ pagination.page }} / {{ Math.max(1, pagination.totalPages) }}
      </span>
      <button
        class="icon-button"
        type="button"
        title="Следующая страница"
        aria-label="Следующая страница"
        :disabled="disabled || !pagination.hasNextPage"
        @click="changePage(pagination.page + 1)"
      >
        <i class="fi fi-rr-angle-small-right" aria-hidden="true"></i>
      </button>
    </div>
  </nav>
</template>

<style scoped>
.table-pagination {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 12px;
  border-top: 1px solid #e2e8f0;
  color: #64748b;
  font-size: 0.76rem;
}

.table-pagination-range {
  font-variant-numeric: tabular-nums;
}

.table-pagination-controls {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.table-pagination-page {
  min-width: 48px;
  color: #334155;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  text-align: center;
}
</style>
