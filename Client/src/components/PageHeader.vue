<script setup>
const props = defineProps({
  title: {
    type: String,
    required: true,
  },
  description: {
    type: String,
    default: '',
  },
})

const descriptionId = `page-description-${Math.random().toString(36).slice(2)}`
</script>

<template>
  <header class="page-header">
    <div class="page-title-group">
      <h1>{{ props.title }}</h1>
      <span
        v-if="props.description"
        class="page-description-control"
      >
        <i
          class="fi fi-rr-info page-description-icon"
          tabindex="0"
          role="img"
          title="Описание страницы"
          :aria-label="`Описание страницы: ${props.description}`"
          :aria-describedby="descriptionId"
          aria-hidden="false"
        ></i>
        <span
          :id="descriptionId"
          class="page-description-tooltip"
          role="tooltip"
        >
          {{ props.description }}
        </span>
      </span>
    </div>
    <div v-if="$slots.actions" class="page-header-actions">
      <slot name="actions" />
    </div>
  </header>
</template>

<style scoped>
.page-title-group,
.page-header-actions {
  display: inline-flex;
  align-items: center;
  gap: 10px;
}

.page-description-control {
  position: relative;
  display: inline-flex;
}

.page-description-icon {
  flex: 0 0 auto;
  color: var(--muted);
  font-size: 1rem;
  line-height: 1;
  cursor: help;
  outline: none;
}

.page-description-icon:hover,
.page-description-icon:focus-visible {
  color: #1d4ed8;
}

.page-description-tooltip {
  position: absolute;
  top: 50%;
  left: calc(100% + 10px);
  z-index: 1100;
  width: min(420px, 60vw);
  padding: 9px 11px;
  border: 1px solid #cbd5e1;
  border-radius: 7px;
  background: #0f172a;
  color: #ffffff;
  font-size: 0.8rem;
  line-height: 1.45;
  white-space: pre-line;
  pointer-events: none;
  opacity: 0;
  visibility: hidden;
  transform: translate(-4px, -50%);
  transition: opacity 0.12s ease, transform 0.12s ease, visibility 0.12s ease;
}

.page-description-control:hover .page-description-tooltip,
.page-description-control:focus-within .page-description-tooltip {
  opacity: 1;
  visibility: visible;
  transform: translate(0, -50%);
}

@media (max-width: 640px) {
  .page-description-tooltip {
    top: calc(100% + 8px);
    left: 0;
    width: min(340px, calc(100vw - 32px));
    transform: translateY(-4px);
  }

  .page-description-control:hover .page-description-tooltip,
  .page-description-control:focus-within .page-description-tooltip {
    transform: translateY(0);
  }
}
</style>
