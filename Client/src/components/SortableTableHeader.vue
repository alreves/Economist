<script setup>
import { computed } from 'vue'

const props = defineProps({
  field: {
    type: String,
    required: true,
  },
  label: {
    type: String,
    required: true,
  },
  sortBy: {
    type: String,
    default: '',
  },
  sortDirection: {
    type: String,
    default: 'Descending',
  },
})

const emit = defineEmits(['sort'])

const active = computed(() => props.sortBy === props.field)
const nextDirection = computed(() =>
  active.value && props.sortDirection === 'Ascending' ? 'Descending' : 'Ascending',
)
const title = computed(() => {
  if (!active.value) return `Сортировать по полю «${props.label}» по возрастанию`
  return props.sortDirection === 'Ascending'
    ? `Сортировка по возрастанию. Нажмите для сортировки по убыванию`
    : `Сортировка по убыванию. Нажмите для сортировки по возрастанию`
})

function sort() {
  emit('sort', { field: props.field, direction: nextDirection.value })
}
</script>

<template>
  <button
    class="sort-header-button"
    :class="{ active }"
    type="button"
    :title="title"
    :aria-label="title"
    @click="sort"
  >
    <span>{{ label }}</span>
    <i
      class="fi"
      :class="active
        ? sortDirection === 'Ascending'
          ? 'fi-rr-arrow-small-up'
          : 'fi-rr-arrow-small-down'
        : 'fi-rr-sort'"
      aria-hidden="true"
    ></i>
  </button>
</template>

<style scoped>
.sort-header-button {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  margin: -4px -5px;
  padding: 4px 5px;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: inherit;
  font: inherit;
  font-weight: inherit;
  text-align: left;
  cursor: pointer;
}

.sort-header-button:hover {
  background: #f1f5f9;
  color: #1d4ed8;
}

.sort-header-button i {
  flex: 0 0 auto;
  font-size: 0.72rem;
  opacity: 0.45;
}

.sort-header-button.active i {
  opacity: 1;
}
</style>
