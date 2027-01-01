<script setup>
import { ref } from 'vue'

const props = defineProps({
  modelValue: {
    type: String,
    default: '',
  },
  filteredRows: {
    type: Number,
    default: 0,
  },
  totalRows: {
    type: Number,
    default: 0,
  },
})

const emit = defineEmits(['update:modelValue'])
const input = ref(null)

function onInput(event) {
  emit('update:modelValue', event.target.value)
}

function clear() {
  emit('update:modelValue', '')
  input.value?.focus()
}

defineExpose({
  focus() {
    input.value?.focus()
  },
})
</script>

<template>
  <div class="table-search-input">
    <div class="table-search-field">
      <i class="fi fi-rr-search" aria-hidden="true"></i>
      <input
        ref="input"
        :value="props.modelValue"
        type="search"
        placeholder="Поиск по видимым столбцам"
        aria-label="Поиск по таблице"
        @input="onInput"
        @keydown.esc="clear"
      />
      <button
        v-if="props.modelValue.trim()"
        class="table-search-clear"
        type="button"
        title="Очистить поиск"
        aria-label="Очистить поиск"
        @click="clear"
      >
        <i class="fi fi-rr-cross-small" aria-hidden="true"></i>
      </button>
    </div>
    <span v-if="props.modelValue.trim()" class="table-search-count">
      Найдено: {{ props.filteredRows }} из {{ props.totalRows }}
    </span>
  </div>
</template>

<style scoped>
.table-search-input {
  display: flex;
  align-items: center;
  gap: 9px;
  min-width: 0;
}

.table-search-field {
  position: relative;
  flex: 1 1 280px;
  min-width: 190px;
}

.table-search-field > i {
  position: absolute;
  top: 50%;
  left: 9px;
  color: #64748b;
  font-size: 0.82rem;
  transform: translateY(-50%);
  pointer-events: none;
}

.table-search-field input {
  height: 32px;
  padding: 4px 30px 4px 29px;
  border-color: #cbd5e1;
  font-size: 0.82rem;
}

.table-search-field input::-webkit-search-cancel-button {
  display: none;
}

.table-search-clear {
  position: absolute;
  top: 50%;
  right: 4px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 25px;
  height: 25px;
  padding: 0;
  border: 0;
  background: transparent;
  color: #64748b;
  transform: translateY(-50%);
}

.table-search-clear:hover {
  color: #1d4ed8;
}

.table-search-count {
  flex: 0 0 auto;
  color: #64748b;
  font-size: 0.73rem;
  white-space: nowrap;
}

@media (max-width: 720px) {
  .table-search-input {
    align-items: flex-start;
    flex-direction: column;
  }

  .table-search-field {
    width: 100%;
  }
}
</style>
