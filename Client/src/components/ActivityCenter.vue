<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import { serviceCostCalculationsApi } from '../api/serviceCostCalculations'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'
import {
  markBackgroundTasksSeen,
  refreshBackgroundTasks,
  startBackgroundTaskPolling,
  stopBackgroundTaskPolling,
  suppressTaskRetry,
  useBackgroundTasks,
} from '../settings/backgroundTasksStore'

const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const timeFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: '2-digit',
  month: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
})

const tasks = useBackgroundTasks()
const root = ref(null)
const panel = ref(null)
const open = ref(false)
const actionError = ref('')
const retryingIds = ref(new Set())
const { panelStyle, schedulePosition } = useFixedDropdownPanel({
  root,
  panel,
  open,
  minWidth: 390,
  maxHeight: 560,
})

const activeTasks = computed(() =>
  tasks.tasks.filter((task) => task.statusId === 2 && !task.errorMessage),
)
const attentionTasks = computed(() =>
  tasks.tasks.filter((task) => Boolean(task.errorMessage)),
)
const hasErrors = computed(() => attentionTasks.value.length > 0)
const badgeCount = computed(
  () => activeTasks.value.length + attentionTasks.value.length + tasks.unseen,
)
const triggerTitle = computed(() => {
  if (!tasks.ready) return 'Фоновые операции'
  const parts = []
  if (activeTasks.value.length) {
    parts.push(`выполняется: ${activeTasks.value.length}`)
  }
  if (attentionTasks.value.length) {
    parts.push(`требуют внимания: ${attentionTasks.value.length}`)
  }
  if (tasks.unseen) parts.push(`новых событий: ${tasks.unseen}`)
  return parts.length
    ? `Фоновые операции — ${parts.join(', ')}`
    : 'Фоновые операции'
})
const groups = computed(() => {
  const attentionIds = new Set(attentionTasks.value.map((task) => String(task.id)))
  const activeIds = new Set(activeTasks.value.map((task) => String(task.id)))
  return [
    {
      key: 'attention',
      title: 'Требуют внимания',
      tasks: attentionTasks.value,
    },
    {
      key: 'active',
      title: 'Выполняются',
      tasks: activeTasks.value,
    },
    {
      key: 'recent',
      title: 'Последние операции',
      tasks: tasks.tasks.filter(
        (task) =>
          !attentionIds.has(String(task.id))
          && !activeIds.has(String(task.id)),
      ),
    },
  ].filter((group) => group.tasks.length)
})

function formatPeriod(value) {
  if (!value) return '—'
  const [year, month] = String(value).split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(month)) return '—'
  const result = periodFormatter.format(new Date(year, month - 1, 1))
  return result ? result[0].toUpperCase() + result.slice(1) : result
}

function formatTime(value) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '—' : timeFormatter.format(date)
}

function taskStatusClass(task) {
  if (isRetrying(task)) return 'active'
  if (task.errorMessage) return 'error'
  if (task.statusId === 2) return 'active'
  if (task.statusId === 3) return 'completed'
  return 'new'
}

function taskTimeLabel(task) {
  if (task.errorMessage) return `Ошибка: ${formatTime(task.completedAtUtc || task.lastActivityAtUtc)}`
  if (task.statusId === 3) return `Завершено: ${formatTime(task.completedAtUtc || task.lastActivityAtUtc)}`
  if (task.statusId === 2) return `Начато: ${formatTime(task.startedAtUtc || task.lastActivityAtUtc)}`
  return `Обновлено: ${formatTime(task.lastActivityAtUtc)}`
}

function setRetrying(taskId, value) {
  const next = new Set(retryingIds.value)
  if (value) next.add(String(taskId))
  else next.delete(String(taskId))
  retryingIds.value = next
}

function isRetrying(task) {
  return retryingIds.value.has(String(task.id))
}

function close() {
  open.value = false
}

function toggle() {
  if (open.value) {
    close()
    return
  }

  actionError.value = ''
  open.value = true
  markBackgroundTasksSeen()
  schedulePosition()
  void refreshBackgroundTasks()
}

async function retryTask(task) {
  if (isRetrying(task)) return
  actionError.value = ''
  setRetrying(task.id, true)
  let started = false
  try {
    await serviceCostCalculationsApi.startProcessing(task.id)
    started = true
    suppressTaskRetry(task.id)
    await refreshBackgroundTasks()
  } catch (error) {
    actionError.value = error.message || 'Не удалось повторить обработку.'
  } finally {
    if (!started) setRetrying(task.id, false)
  }
}

function isOwnedTarget(target) {
  return root.value?.contains(target) || panel.value?.contains(target)
}

function closeOnOutsideClick(event) {
  if (open.value && !isOwnedTarget(event.target)) close()
}

function onKeydown(event) {
  if (event.key === 'Escape') close()
}

onMounted(() => {
  startBackgroundTaskPolling()
  document.addEventListener('pointerdown', closeOnOutsideClick)
  document.addEventListener('keydown', onKeydown)
})

watch(
  () => tasks.tasks,
  (nextTasks) => {
    if (!retryingIds.value.size) return
    const next = new Set(retryingIds.value)
    for (const taskId of next) {
      const task = nextTasks.find((item) => String(item.id) === taskId)
      if (!task || !task.errorMessage || task.canRetry) next.delete(taskId)
    }
    if (next.size !== retryingIds.value.size) retryingIds.value = next
  },
  { deep: true },
)

onBeforeUnmount(() => {
  stopBackgroundTaskPolling()
  document.removeEventListener('pointerdown', closeOnOutsideClick)
  document.removeEventListener('keydown', onKeydown)
})
</script>

<template>
  <div class="activity-center">
    <button
      ref="root"
      class="icon-button activity-trigger"
      :class="{ active: open, warning: hasErrors, busy: activeTasks.length }"
      type="button"
      :title="triggerTitle"
      :aria-label="triggerTitle"
      :aria-expanded="open"
      aria-haspopup="dialog"
      @click="toggle"
    >
      <i
        class="fi"
        :class="activeTasks.length ? 'fi-rr-spinner' : hasErrors ? 'fi-rr-triangle-warning' : 'fi-rr-bell'"
        aria-hidden="true"
      ></i>
      <span v-if="badgeCount" class="activity-badge">{{ badgeCount }}</span>
    </button>

    <Teleport to="body">
      <Transition name="activity-panel">
        <aside
          v-if="open"
          ref="panel"
          class="activity-panel"
          :style="panelStyle"
          role="dialog"
          aria-label="Фоновые операции"
        >
          <header class="activity-panel-header">
            <div class="activity-panel-title">
              <strong>Фоновые операции</strong>
              <span>{{ activeTasks.length ? `Выполняется: ${activeTasks.length}` : 'Все задачи актуальны' }}</span>
            </div>
            <button
              class="icon-button"
              type="button"
              title="Обновить список"
              aria-label="Обновить список"
              :disabled="tasks.loading"
              @click="refreshBackgroundTasks({ silent: false })"
            >
              <i class="fi fi-rr-refresh" aria-hidden="true"></i>
            </button>
          </header>

          <p v-if="actionError" class="activity-action-error">{{ actionError }}</p>
          <p v-if="tasks.error" class="activity-action-error">{{ tasks.error }}</p>

          <div v-if="tasks.loading && !tasks.ready" class="activity-empty">
            <i class="fi fi-rr-spinner" aria-hidden="true"></i>
            Загрузка операций…
          </div>
          <div v-else-if="!tasks.tasks.length" class="activity-empty">
            <i class="fi fi-rr-bell" aria-hidden="true"></i>
            Фоновых операций пока нет
          </div>
          <div v-else class="activity-scroll">
            <section v-for="group in groups" :key="group.key" class="activity-group">
              <h3>{{ group.title }}</h3>
              <article
                v-for="task in group.tasks"
                :key="task.id"
                class="activity-task"
                :class="`task-${taskStatusClass(task)}`"
              >
                <div class="activity-task-header">
                  <div class="activity-task-title">
                    <strong>Документ {{ task.documentNumber }}</strong>
                    <span>{{ formatPeriod(task.periodMonth) }}</span>
                  </div>
                  <span class="activity-task-status" :class="taskStatusClass(task)">
                    <i
                      v-if="isRetrying(task)"
                      class="fi fi-rr-spinner"
                      aria-hidden="true"
                    ></i>
                    {{ isRetrying(task) ? 'Запуск…' : task.statusName }}
                  </span>
                </div>

                <p v-if="task.errorMessage" class="activity-task-error">
                  {{ task.errorMessage }}
                </p>

                <div class="activity-task-footer">
                  <span class="activity-task-time">{{ taskTimeLabel(task) }}</span>
                  <div class="activity-task-actions">
                    <button
                      v-if="task.canRetry"
                      class="icon-button primary"
                      type="button"
                      title="Повторить обработку"
                      aria-label="Повторить обработку"
                      :disabled="isRetrying(task)"
                      @click="retryTask(task)"
                    >
                      <i class="fi fi-rr-rotate-right" aria-hidden="true"></i>
                    </button>
                    <RouterLink
                      class="activity-open-link"
                      :to="{
                        path: '/service-cost-calculations',
                        query: { documentId: task.id },
                      }"
                      @click="close"
                    >
                      Открыть документ
                    </RouterLink>
                  </div>
                </div>
              </article>
            </section>
          </div>
        </aside>
      </Transition>
    </Teleport>
  </div>
</template>

<style>
.activity-center {
  display: inline-flex;
  flex: 0 0 auto;
}

.activity-trigger {
  position: relative;
  width: 34px;
  height: 34px;
  color: #475569;
}

.activity-trigger.active,
.activity-trigger.busy {
  color: #1d4ed8;
}

.activity-trigger.warning {
  color: #b45309;
}

.activity-trigger.busy i {
  animation: activity-spin 1.4s linear infinite;
}

.activity-badge {
  position: absolute;
  top: -6px;
  right: -6px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 18px;
  height: 18px;
  padding: 0 5px;
  border: 2px solid #ffffff;
  border-radius: 999px;
  background: #2563eb;
  color: #ffffff;
  font-size: 0.63rem;
  font-weight: 700;
  line-height: 1;
}

.activity-trigger.warning .activity-badge {
  background: #d97706;
}

.activity-panel {
  position: fixed;
  z-index: 1250;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  box-shadow: 0 18px 42px rgba(15, 23, 42, 0.2);
}

.activity-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 12px 14px;
  border-bottom: 1px solid #e2e8f0;
  background: #f8fafc;
}

.activity-panel-title {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.activity-panel-title strong {
  color: #0f172a;
  font-size: 0.9rem;
}

.activity-panel-title span {
  color: #64748b;
  font-size: 0.72rem;
}

.activity-scroll {
  flex: 1;
  min-height: 0;
  overflow-y: auto;
  padding: 8px 10px 12px;
}

.activity-group + .activity-group {
  margin-top: 12px;
}

.activity-group h3 {
  margin: 0 3px 6px;
  color: #64748b;
  font-size: 0.68rem;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.activity-task {
  padding: 10px 11px;
  border: 1px solid #e2e8f0;
  border-left: 3px solid #cbd5e1;
  border-radius: 8px;
  background: #ffffff;
}

.activity-task + .activity-task {
  margin-top: 7px;
}

.activity-task.task-active {
  border-left-color: #3b82f6;
}

.activity-task.task-completed {
  border-left-color: #22c55e;
}

.activity-task.task-error {
  border-left-color: #ef4444;
  background: #fffafa;
}

.activity-task-header,
.activity-task-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.activity-task-title {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.activity-task-title strong {
  color: #1e293b;
  font-size: 0.82rem;
}

.activity-task-title span,
.activity-task-time {
  color: #64748b;
  font-size: 0.71rem;
}

.activity-task-status {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  flex: 0 0 auto;
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 0.68rem;
  font-weight: 600;
  white-space: nowrap;
}

.activity-task-status.active {
  background: #dbeafe;
  color: #1d4ed8;
}

.activity-task-status.completed {
  background: #dcfce7;
  color: #166534;
}

.activity-task-status.error {
  background: #fee2e2;
  color: #b91c1c;
}

.activity-task-status.new {
  background: #f1f5f9;
  color: #475569;
}

.activity-task-status i {
  animation: activity-spin 1.4s linear infinite;
}

.activity-task-error {
  margin: 7px 0 0;
  padding: 6px 8px;
  border-radius: 6px;
  background: #fef2f2;
  color: #991b1b;
  font-size: 0.72rem;
  line-height: 1.4;
  overflow-wrap: anywhere;
}

.activity-task-footer {
  margin-top: 9px;
}

.activity-task-actions {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex: 0 0 auto;
}

.activity-open-link {
  color: #1d4ed8;
  font-size: 0.74rem;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
}

.activity-open-link:hover {
  text-decoration: underline;
}

.activity-empty {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 120px;
  padding: 20px;
  color: #64748b;
  font-size: 0.8rem;
  text-align: center;
}

.activity-action-error {
  margin: 8px 10px 0;
  padding: 7px 9px;
  border: 1px solid #fecaca;
  border-radius: 6px;
  background: #fef2f2;
  color: #991b1b;
  font-size: 0.74rem;
}

.activity-panel-enter-active,
.activity-panel-leave-active {
  transition: opacity 0.12s ease, transform 0.12s ease;
}

.activity-panel-enter-from,
.activity-panel-leave-to {
  opacity: 0;
  transform: translateY(-4px);
}

@keyframes activity-spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
