<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'
import { formatPeriodSummary, localDateString } from '../utils/period'

const WEEKDAYS = ['Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб', 'Вс']
const monthFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const monthNameFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
})
const fullDateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'long',
  year: 'numeric',
})

const props = defineProps({
  id: {
    type: String,
    default: undefined,
  },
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

const root = ref(null)
const panel = ref(null)
const open = ref(false)
const displayMonth = ref(startOfMonth(new Date()))
const pendingStart = ref(null)
const hoveredDate = ref('')
const quickPeriodAnchor = ref(localDateString())
const panelId = `period-picker-${Math.random().toString(36).slice(2)}`
const { panelStyle, schedulePosition } = useFixedDropdownPanel({
  root,
  panel,
  open,
  minWidth: 860,
  maxHeight: 450,
})

const from = computed(() => normalizeDate(props.modelValue?.from))
const to = computed(() => normalizeDate(props.modelValue?.to) || from.value)
const displayValue = computed(() =>
  from.value ? formatPeriodSummary({ from: from.value, to: to.value }) : 'Выберите период',
)
const calendarMonths = computed(() =>
  [0, 1, 2].map(
    (offset) =>
      new Date(displayMonth.value.getFullYear(), displayMonth.value.getMonth() + offset, 1),
  ),
)
const calendarRangeLabel = computed(() => {
  const first = calendarMonths.value[0]
  const last = calendarMonths.value[calendarMonths.value.length - 1]
  return first.getFullYear() === last.getFullYear()
    ? `${capitalize(monthNameFormatter.format(first))} — ${monthLabel(last)}`
    : `${monthLabel(first)} — ${monthLabel(last)}`
})
const quickPeriods = computed(() => {
  const today = parseDate(quickPeriodAnchor.value) || new Date()
  const year = today.getFullYear()
  const month = today.getMonth()
  const previousMonth = new Date(year, month - 1, 1)
  const quarterStartMonth = Math.floor(month / 3) * 3

  return [
    {
      key: 'current-month',
      label: 'Текущий месяц',
      from: dateValue(new Date(year, month, 1)),
      to: dateValue(new Date(year, month + 1, 0)),
    },
    {
      key: 'previous-month',
      label: 'Прошлый месяц',
      from: dateValue(
        new Date(previousMonth.getFullYear(), previousMonth.getMonth(), 1),
      ),
      to: dateValue(
        new Date(previousMonth.getFullYear(), previousMonth.getMonth() + 1, 0),
      ),
    },
    {
      key: 'current-quarter',
      label: 'Текущий квартал',
      from: dateValue(new Date(year, quarterStartMonth, 1)),
      to: dateValue(new Date(year, quarterStartMonth + 3, 0)),
    },
    {
      key: 'current-year',
      label: 'Текущий год',
      from: `${year}-01-01`,
      to: `${year}-12-31`,
    },
  ]
})
const previewRange = computed(() => {
  if (pendingStart.value) {
    const candidate = normalizeDate(hoveredDate.value) || pendingStart.value
    return {
      from: candidate < pendingStart.value ? candidate : pendingStart.value,
      to: candidate < pendingStart.value ? pendingStart.value : candidate,
      pending: true,
    }
  }
  return { from: from.value, to: to.value, pending: false }
})

function startOfMonth(date) {
  return new Date(date.getFullYear(), date.getMonth(), 1)
}

function parseDate(value) {
  const [year, month, day] = String(value || '').split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(month) || !Number.isFinite(day)) {
    return null
  }
  return new Date(year, month - 1, day)
}

function normalizeDate(value) {
  return /^\d{4}-\d{2}-\d{2}$/.test(String(value || '')) ? value : ''
}

function dateValue(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function buildCalendarDays(monthDate) {
  const year = monthDate.getFullYear()
  const month = monthDate.getMonth()
  const first = new Date(year, month, 1)
  const mondayOffset = (first.getDay() + 6) % 7
  const start = new Date(year, month, 1 - mondayOffset)
  return Array.from({ length: 42 }, (_, index) => {
    const date = new Date(start)
    date.setDate(start.getDate() + index)
    return {
      date,
      value: dateValue(date),
      day: date.getDate(),
      otherMonth: date.getMonth() !== month,
    }
  })
}

function monthLabel(date) {
  return capitalize(monthFormatter.format(date))
}

function capitalize(value) {
  return value ? value[0].toUpperCase() + value.slice(1) : value
}

function monthKey(date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`
}

function fullDateLabel(value) {
  const date = parseDate(value)
  return date ? fullDateFormatter.format(date) : ''
}

function isDisabled(value) {
  const year = Number(value.slice(0, 4))
  return year < 2000 || year > 2100
}

function isToday(value) {
  return value === localDateString()
}

function isRangeStart(value) {
  return previewRange.value.from === value
}

function isRangeEnd(value) {
  return previewRange.value.to === value
}

function isInRange(value) {
  return Boolean(
    previewRange.value.from
    && previewRange.value.to
    && value >= previewRange.value.from
    && value <= previewRange.value.to,
  )
}

function moveMonth(delta) {
  displayMonth.value = new Date(
    displayMonth.value.getFullYear(),
    displayMonth.value.getMonth() + delta,
    1,
  )
}

function openPicker() {
  if (props.disabled) return
  quickPeriodAnchor.value = localDateString()
  const anchor = parseDate(from.value) || new Date()
  displayMonth.value = startOfMonth(anchor)
  pendingStart.value = null
  hoveredDate.value = ''
  open.value = true
  schedulePosition()
}

function close() {
  open.value = false
  pendingStart.value = null
  hoveredDate.value = ''
}

function toggle() {
  if (open.value) close()
  else openPicker()
}

function chooseDate(value) {
  if (isDisabled(value)) return
  if (!pendingStart.value) {
    pendingStart.value = value
    hoveredDate.value = value
    const date = parseDate(value)
    if (date) displayMonth.value = startOfMonth(date)
    return
  }

  const first = pendingStart.value < value ? pendingStart.value : value
  const second = pendingStart.value < value ? value : pendingStart.value
  const period = { from: first, to: second }
  emit('update:modelValue', period)
  emit('change', period)
  close()
}

function isQuickPeriod(period) {
  return from.value === period.from && to.value === period.to
}

function chooseQuickPeriod(period) {
  const value = { from: period.from, to: period.to }
  emit('update:modelValue', value)
  emit('change', value)
  close()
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
  <div ref="root" class="period-picker" :class="{ disabled }" @focusout="closeOnFocusOut">
    <input
      :id="id || idPrefix"
      class="period-picker-input"
      :value="displayValue"
      :disabled="disabled"
      :aria-expanded="open"
      :aria-controls="panelId"
      aria-haspopup="dialog"
      aria-label="Период с точными датами"
      readonly
      @click="toggle"
      @keydown="onKeydown"
    />
    <button
      class="period-picker-arrow"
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
    <Transition name="period-panel">
      <div
        v-if="open"
        :id="panelId"
        ref="panel"
        class="period-panel"
        :style="panelStyle"
        role="dialog"
        aria-label="Выбор диапазона дат"
      >
        <div class="period-panel-header">
          <button
            class="icon-button"
            type="button"
            title="Предыдущий месяц"
            aria-label="Предыдущий месяц"
            @click="moveMonth(-1)"
          >
            <i class="fi fi-rr-angle-small-left" aria-hidden="true"></i>
          </button>
          <strong>{{ calendarRangeLabel }}</strong>
          <button
            class="icon-button"
            type="button"
            title="Следующий месяц"
            aria-label="Следующий месяц"
            @click="moveMonth(1)"
          >
            <i class="fi fi-rr-angle-small-right" aria-hidden="true"></i>
          </button>
        </div>

        <div
          class="period-quick-actions"
          role="group"
          aria-label="Быстрый выбор периода"
        >
          <button
            v-for="period in quickPeriods"
            :key="period.key"
            class="period-quick-action"
            :class="{ active: isQuickPeriod(period) }"
            type="button"
            :aria-pressed="isQuickPeriod(period)"
            @click="chooseQuickPeriod(period)"
          >
            {{ period.label }}
          </button>
        </div>

        <div class="calendar-months">
          <section
            v-for="month in calendarMonths"
            :key="monthKey(month)"
            class="month-calendar"
          >
            <h4>{{ monthLabel(month) }}</h4>
            <div class="calendar-weekdays" aria-hidden="true">
              <span v-for="weekday in WEEKDAYS" :key="weekday">{{ weekday }}</span>
            </div>
            <div class="calendar-grid">
              <template
                v-for="item in buildCalendarDays(month)"
                :key="item.value"
              >
                <span
                  v-if="item.otherMonth"
                  class="calendar-day calendar-day-empty"
                  aria-hidden="true"
                ></span>
                <button
                  v-else
                  class="calendar-day"
                  :class="{
                    today: isToday(item.value),
                    'in-range': isInRange(item.value),
                    'range-start': isRangeStart(item.value),
                    'range-end': isRangeEnd(item.value),
                  }"
                  type="button"
                  :disabled="isDisabled(item.value)"
                  :aria-label="fullDateLabel(item.value)"
                  :aria-pressed="isInRange(item.value)"
                  @mousedown.prevent
                  @mouseenter="pendingStart && (hoveredDate = item.value)"
                  @click="chooseDate(item.value)"
                >
                  {{ item.day }}
                </button>
              </template>
            </div>
          </section>
        </div>

        <p class="period-panel-hint">
          <template v-if="pendingStart">
            Начало: {{ fullDateLabel(pendingStart) }}. Выберите дату окончания.
          </template>
          <template v-else>
            Выберите начало и окончание периода.
          </template>
        </p>
      </div>
    </Transition>
  </Teleport>
</template>

<style scoped>
.period-picker {
  position: relative;
  width: 100%;
}

.period-picker.disabled {
  opacity: 0.6;
}

.period-picker-input {
  height: var(--control-height);
  padding: 7px 44px 7px 12px;
  border-color: #cbd5e1;
  font-size: 1rem;
  font-weight: 500;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
  white-space: nowrap;
  text-overflow: ellipsis;
}

.period-picker-input:focus {
  border-color: #60a5fa;
  outline: 2px solid rgba(37, 99, 235, 0.12);
  outline-offset: 0;
}

.period-picker-arrow {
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

.period-picker-arrow:hover:not(:disabled) {
  background: #eff6ff;
  color: #1d4ed8;
}

.period-picker-arrow.open {
  color: #1d4ed8;
}
</style>

<style>
.period-panel {
  position: fixed;
  z-index: 1200;
  padding: 12px;
  overflow-y: auto;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  box-shadow: 0 14px 34px rgba(15, 23, 42, 0.18);
}

.period-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 10px;
  color: #0f172a;
  font-size: 1.05rem;
}

.period-quick-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin-bottom: 10px;
  padding-bottom: 10px;
  border-bottom: 1px solid #e2e8f0;
}

.period-quick-action {
  min-height: 30px;
  padding: 4px 10px;
  border: 1px solid #cbd5e1;
  border-radius: 7px;
  background: #ffffff;
  color: #475569;
  font-size: 0.8rem;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 0.12s ease, border-color 0.12s ease, color 0.12s ease;
}

.period-quick-action:hover {
  background: #f8fafc;
  color: #1d4ed8;
}

.period-quick-action.active {
  background: #eff6ff;
  color: #1d4ed8;
}

.calendar-months {
  display: grid;
  grid-template-columns: repeat(3, minmax(250px, 1fr));
  gap: 14px;
  min-width: max-content;
}

.month-calendar h4 {
  margin: 0 0 7px;
  color: #334155;
  font-size: 0.9rem;
  text-align: center;
  text-transform: capitalize;
}

.calendar-weekdays,
.calendar-grid {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 3px;
}

.calendar-weekdays {
  margin-bottom: 4px;
  color: #64748b;
  font-size: 0.72rem;
  font-weight: 600;
  text-align: center;
}

.calendar-day {
  position: relative;
  min-height: 36px;
  padding: 4px;
  border: 1px solid transparent;
  border-radius: 7px;
  background: transparent;
  color: #334155;
  font-size: 0.86rem;
  font-variant-numeric: tabular-nums;
}

.calendar-day:hover:not(:disabled) {
  background: #f1f5f9;
  color: #1d4ed8;
}

.calendar-day.today {
  border-color: #bfdbfe;
}

.calendar-day.in-range {
  border-radius: 0;
  background: #dbeafe;
  color: #1e3a8a;
}

.calendar-day.range-start,
.calendar-day.range-end {
  border-color: #3b82f6;
  border-radius: 7px;
  background: #2563eb;
  color: #ffffff;
  font-weight: 700;
}

.calendar-day:disabled {
  opacity: 0.35;
}

.calendar-day-empty {
  border: 0;
  background: transparent;
  pointer-events: none;
}

.period-panel-hint {
  margin: 10px 2px 0;
  color: #64748b;
  font-size: 0.76rem;
  line-height: 1.35;
}

.period-panel-enter-active,
.period-panel-leave-active {
  transition: opacity 0.12s ease, transform 0.12s ease;
}

.period-panel-enter-from,
.period-panel-leave-to {
  opacity: 0;
  transform: translateY(-3px);
}

@media (max-width: 900px) {
  .period-panel {
    overflow-x: auto;
  }
}
</style>
