<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'

const MONTHS = [
  'Январь',
  'Февраль',
  'Март',
  'Апрель',
  'Май',
  'Июнь',
  'Июль',
  'Август',
  'Сентябрь',
  'Октябрь',
  'Ноябрь',
  'Декабрь',
]

const formatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})

const props = defineProps({
  id: {
    type: String,
    default: undefined,
  },
  modelValue: {
    type: String,
    default: '',
  },
  ariaLabel: {
    type: String,
    default: 'Выбрать месяц',
  },
  disabled: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['update:modelValue', 'change'])

const root = ref(null)
const panel = ref(null)
const open = ref(false)
const displayYear = ref(currentMonthParts().year)
const panelId = `month-picker-${Math.random().toString(36).slice(2)}`
const { panelStyle, schedulePosition } = useFixedDropdownPanel({
  root,
  panel,
  open,
  minWidth: 310,
})

const selectedYear = computed(() => parseMonth(props.modelValue).year)
const selectedMonth = computed(() => parseMonth(props.modelValue).month)
const displayValue = computed(() => {
  const { year, month } = parseMonth(props.modelValue)
  return Number.isFinite(year) && Number.isFinite(month)
    ? capitalize(formatter.format(new Date(year, month - 1, 1)))
    : 'Выберите месяц'
})

function currentMonthParts() {
  const today = new Date()
  return { year: today.getFullYear(), month: today.getMonth() + 1 }
}

function parseMonth(value) {
  const [year, month] = String(value || '').split('-').map(Number)
  return { year, month }
}

function capitalize(value) {
  return value ? value[0].toUpperCase() + value.slice(1) : value
}

function openPicker() {
  if (props.disabled) return
  displayYear.value = selectedYear.value || currentMonthParts().year
  open.value = true
  schedulePosition()
}

function close() {
  open.value = false
}

function toggle() {
  if (open.value) close()
  else openPicker()
}

function changeYear(delta) {
  displayYear.value += delta
}

function chooseMonth(month) {
  const value = `${displayYear.value}-${String(month).padStart(2, '0')}`
  emit('update:modelValue', value)
  emit('change', value)
  close()
}

function isCurrentMonth(month) {
  const current = currentMonthParts()
  return displayYear.value === current.year && month === current.month
}

function isSelectedMonth(month) {
  return displayYear.value === selectedYear.value && month === selectedMonth.value
}

function isOwnedTarget(target) {
  return root.value?.contains(target) || panel.value?.contains(target)
}

function closeOnOutsideClick(event) {
  if (!isOwnedTarget(event.target)) close()
}

function closeOnFocusOut(event) {
  if (!isOwnedTarget(event.relatedTarget)) close()
}

function onKeydown(event) {
  if (event.key === 'Escape') {
    close()
    return
  }
  if (event.key === 'Enter' || event.key === ' ') {
    event.preventDefault()
    if (open.value) close()
    else openPicker()
  }
}

watch(
  () => props.disabled,
  (disabled) => {
    if (disabled) close()
  },
)

onMounted(() => document.addEventListener('pointerdown', closeOnOutsideClick))
onBeforeUnmount(() => document.removeEventListener('pointerdown', closeOnOutsideClick))
</script>

<template>
  <div ref="root" class="month-picker" :class="{ disabled }" @focusout="closeOnFocusOut">
    <input
      :id="id"
      class="month-picker-input"
      :value="displayValue"
      :aria-label="ariaLabel"
      :disabled="disabled"
      :aria-expanded="open"
      :aria-controls="panelId"
      aria-haspopup="dialog"
      readonly
      @click="toggle"
      @keydown="onKeydown"
    />
    <button
      class="month-picker-arrow"
      :class="{ open }"
      type="button"
      tabindex="-1"
      title="Открыть календарь"
      aria-label="Открыть календарь"
      :disabled="disabled"
      @click="toggle"
    >
      <i class="fi fi-rr-calendar" aria-hidden="true"></i>
    </button>
  </div>

  <Teleport to="body">
    <Transition name="month-panel">
      <div
        v-if="open"
        :id="panelId"
        ref="panel"
        class="month-panel"
        :style="panelStyle"
        role="dialog"
        aria-label="Выбор месяца"
      >
        <div class="month-panel-header">
          <button
            class="icon-button"
            type="button"
            title="Предыдущий год"
            aria-label="Предыдущий год"
            @click="changeYear(-1)"
          >
            <i class="fi fi-rr-angle-small-left" aria-hidden="true"></i>
          </button>
          <strong>{{ displayYear }}</strong>
          <button
            class="icon-button"
            type="button"
            title="Следующий год"
            aria-label="Следующий год"
            @click="changeYear(1)"
          >
            <i class="fi fi-rr-angle-small-right" aria-hidden="true"></i>
          </button>
        </div>
        <div class="month-grid">
          <button
            v-for="(monthName, index) in MONTHS"
            :key="monthName"
            class="month-option"
            :class="{
              selected: isSelectedMonth(index + 1),
              current: isCurrentMonth(index + 1),
            }"
            type="button"
            @mousedown.prevent
            @click="chooseMonth(index + 1)"
          >
            <span>{{ monthName }}</span>
            <i
              v-if="isSelectedMonth(index + 1)"
              class="fi fi-rr-check"
              aria-hidden="true"
            ></i>
          </button>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

<style scoped>
.month-picker {
  position: relative;
  width: 100%;
}

.month-picker.disabled {
  opacity: 0.6;
}

.month-picker-input {
  height: var(--control-height);
  padding: 7px 44px 7px 12px;
  border-color: #cbd5e1;
  font-size: 1rem;
  font-weight: 500;
  cursor: pointer;
  text-transform: capitalize;
}

.month-picker-input:focus {
  border-color: #60a5fa;
  outline: 2px solid rgba(37, 99, 235, 0.12);
  outline-offset: 0;
}

.month-picker-arrow {
  position: absolute;
  top: 50%;
  right: 5px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  padding: 0;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: #64748b;
  transform: translateY(-50%);
}

.month-picker-arrow:hover:not(:disabled) {
  background: #eff6ff;
  color: #1d4ed8;
}

.month-picker-arrow.open {
  color: #1d4ed8;
}
</style>

<style>
.month-panel {
  position: fixed;
  z-index: 1200;
  padding: 12px;
  overflow-y: auto;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  box-shadow: 0 14px 34px rgba(15, 23, 42, 0.18);
}

.month-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 10px;
  color: #0f172a;
  font-size: 1.08rem;
}

.month-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
}

.month-option {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 4px;
  min-height: 42px;
  padding: 6px 8px;
  border: 1px solid transparent;
  border-radius: 7px;
  background: transparent;
  color: #334155;
  font-size: 0.88rem;
  text-align: left;
}

.month-option:hover {
  background: #f1f5f9;
  color: #1d4ed8;
}

.month-option.current {
  border-color: #bfdbfe;
}

.month-option.selected {
  border-color: #93c5fd;
  background: #eff6ff;
  color: #1d4ed8;
  font-weight: 600;
}

.month-option i {
  flex: 0 0 auto;
  font-size: 0.8rem;
}

.month-panel-enter-active,
.month-panel-leave-active {
  transition: opacity 0.12s ease, transform 0.12s ease;
}

.month-panel-enter-from,
.month-panel-leave-to {
  opacity: 0;
  transform: translateY(-3px);
}
</style>
