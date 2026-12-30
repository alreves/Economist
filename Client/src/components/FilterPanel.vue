<script setup>
import { computed, ref } from 'vue'

const props = defineProps({
  defaultOpen: {
    type: Boolean,
    default: false,
  },
})

const open = ref(props.defaultOpen)
const panelId = `filter-panel-${Math.random().toString(36).slice(2)}`
const buttonTitle = computed(() =>
  open.value ? 'Скрыть фильтры' : 'Показать фильтры',
)
</script>

<template>
  <section class="filter-section">
    <div class="filter-toggle-row">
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
  justify-content: flex-end;
}

.filter-toggle {
  flex: 0 0 auto;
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
