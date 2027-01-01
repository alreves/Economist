import { reactive } from 'vue'
import { serviceCostCalculationsApi } from '../api/serviceCostCalculations'

const POLL_INTERVAL_MS = 3000

const state = reactive({
  tasks: [],
  loading: false,
  ready: false,
  error: '',
  unseen: 0,
  lastUpdatedAt: null,
})

let pollTimer = null
let refreshPromise = null
const retrySuppressedUntil = new Map()

function isRetrySuppressed(task) {
  const until = retrySuppressedUntil.get(String(task.id))
  if (!until) return false
  if (Date.now() < until) return true
  retrySuppressedUntil.delete(String(task.id))
  return false
}

export async function refreshBackgroundTasks({ silent = true } = {}) {
  if (refreshPromise) return refreshPromise
  if (!silent) state.loading = true

  refreshPromise = serviceCostCalculationsApi
    .getActivity(20)
    .then((tasks) => {
      const previousById = new Map(
        state.tasks.map((task) => [String(task.id), task]),
      )
      let unseen = state.unseen

      for (const task of tasks) {
        const previous = previousById.get(String(task.id))
        if (!previous) continue
        if (previous.statusId === 2 && task.statusId === 3) unseen += 1
      }

      state.tasks = tasks.map((task) =>
        isRetrySuppressed(task) ? { ...task, canRetry: false } : task,
      )
      state.unseen = unseen
      state.ready = true
      state.error = ''
      state.lastUpdatedAt = new Date().toISOString()
      return state.tasks
    })
    .catch((error) => {
      state.error = error.message || 'Не удалось обновить фоновые операции.'
      return state.tasks
    })
    .finally(() => {
      state.loading = false
      refreshPromise = null
    })

  return refreshPromise
}

export function markBackgroundTasksSeen() {
  state.unseen = 0
}

export function suppressTaskRetry(taskId, durationMs = 10_000) {
  retrySuppressedUntil.set(String(taskId), Date.now() + durationMs)
  const task = state.tasks.find((item) => String(item.id) === String(taskId))
  if (task) task.canRetry = false
}

export function startBackgroundTaskPolling() {
  if (pollTimer !== null) return
  void refreshBackgroundTasks()
  pollTimer = window.setInterval(() => {
    void refreshBackgroundTasks()
  }, POLL_INTERVAL_MS)
}

export function stopBackgroundTaskPolling() {
  if (pollTimer === null) return
  window.clearInterval(pollTimer)
  pollTimer = null
}

export function useBackgroundTasks() {
  return state
}
