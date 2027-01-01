import { computed, reactive } from 'vue'
import {
  getCachedUserSetting,
  saveUserSetting,
} from './userSettingsStore'
import { monthEndDate, readWorkspacePeriod } from '../utils/period'

const SETTING_KEY = 'filters.period'
const state = reactive({
  from: '',
  to: '',
})
let initialized = false

function normalizePeriod(period) {
  const normalize = (value, endOfMonth) => {
    const text = String(value || '')
    if (/^\d{4}-\d{2}-\d{2}$/.test(text)) return text
    if (/^\d{4}-\d{2}$/.test(text)) {
      return endOfMonth ? monthEndDate(text) : `${text}-01`
    }
    return ''
  }
  const from = normalize(period?.from, false)
  const to = normalize(period?.to || period?.from, true)
  if (!from || !to) return null
  if (from > to) return { from: to, to: from }
  return { from, to }
}

function applyPeriod(period, persist) {
  const normalized = normalizePeriod(period)
  if (!normalized) return false
  const changed = state.from !== normalized.from || state.to !== normalized.to
  state.from = normalized.from
  state.to = normalized.to
  if (persist && changed) {
    void saveUserSetting(SETTING_KEY, normalized).catch(() => {
      // filtering remains usable if the preference cannot be saved
    })
  }
  return changed
}

export function initializePeriodFilter() {
  if (initialized) return
  initialized = true
  applyPeriod(getCachedUserSetting(SETTING_KEY), false)
}

export function hasGlobalPeriod() {
  return Boolean(state.from && state.to)
}

export function setGlobalPeriod(period) {
  return applyPeriod(period, true)
}

export function acceptWorkspacePeriod(workspace) {
  if (hasGlobalPeriod()) return
  applyPeriod(readWorkspacePeriod(workspace), true)
}

export function useGlobalPeriod() {
  return computed({
    get: () => ({ from: state.from, to: state.to }),
    set: (period) => applyPeriod(period, true),
  })
}
