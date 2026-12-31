<script setup>
import { computed, ref } from 'vue'

const props = defineProps({
  defaultOpen: {
    type: Boolean,
    default: false,
  },
  summary: {
    type: [String, Array],
    default: '',
  },
})

const open = ref(props.defaultOpen)
const panelId = `filter-panel-${Math.random().toString(36).slice(2)}`
const buttonTitle = computed(() =>
  open.value ? 'Скрыть фильтры' : 'Показать фильтры',
)
const summaryItems = computed(() =>
  (Array.isArray(props.summary) ? props.summary : [props.summary])
    .map((item) => String(item || '').trim())
    .filter(Boolean),
)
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
      <button
        class="icon-button filter-toggle"
        :class="{ primary: open }"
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

    <Transition name="filter-panel">
      <div v-if="open" :id="panelId" class="card filter-panel">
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

.filter-toggle {
  flex: 0 0 auto;
  margin-left: auto;
}

.filter-panel {
  margin-top: 8px;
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
