<script setup>
import { computed } from 'vue'
import MonthPicker from './MonthPicker.vue'

const props = defineProps({
  idPrefix: {
    type: String,
    default: 'period',
  },
  modelValue: {
    type: Object,
    default: () => ({ from: '', to: '' }),
  },
  disabled: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['update:modelValue', 'change'])

const from = computed(() => props.modelValue?.from || '')
const to = computed(() => props.modelValue?.to || '')

function updateFrom(value) {
  const nextTo = to.value && value > to.value ? value : to.value
  const period = { from: value, to: nextTo }
  emit('update:modelValue', period)
  emit('change', period)
}

function updateTo(value) {
  const nextFrom = from.value && value < from.value ? value : from.value
  const period = { from: nextFrom, to: value }
  emit('update:modelValue', period)
  emit('change', period)
}
</script>

<template>
  <div class="period-range-picker">
    <div class="period-range-field">
      <span>С месяца</span>
      <MonthPicker
        :id="`${idPrefix}-from`"
        :model-value="from"
        aria-label="Начало периода"
        :disabled="disabled"
        @update:model-value="updateFrom"
      />
    </div>
    <span class="period-range-separator" aria-hidden="true">—</span>
    <div class="period-range-field">
      <span>По месяц</span>
      <MonthPicker
        :id="`${idPrefix}-to`"
        :model-value="to"
        aria-label="Окончание периода"
        :disabled="disabled"
        @update:model-value="updateTo"
      />
    </div>
  </div>
</template>

<style scoped>
.period-range-picker {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr);
  align-items: end;
  gap: 10px;
  width: 100%;
}

.period-range-field {
  display: flex;
  flex-direction: column;
  gap: 5px;
  min-width: 0;
}

.period-range-field > span {
  color: var(--muted);
  font-size: 0.76rem;
}

.period-range-separator {
  padding-bottom: 10px;
  color: #64748b;
}

@media (max-width: 640px) {
  .period-range-picker {
    grid-template-columns: 1fr;
  }

  .period-range-separator {
    display: none;
  }
}
</style>
