<script setup>
import { nextTick, onBeforeUnmount, ref, watch } from 'vue'

const props = defineProps({
  open: {
    type: Boolean,
    default: false,
  },
  title: {
    type: String,
    default: 'Подтверждение',
  },
  message: {
    type: String,
    default: '',
  },
  confirmLabel: {
    type: String,
    default: 'Подтвердить',
  },
  cancelLabel: {
    type: String,
    default: 'Отмена',
  },
  danger: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['confirm', 'cancel'])
const confirmButton = ref(null)

function cancel() {
  if (props.open) emit('cancel')
}

function onKeydown(event) {
  if (props.open && event.key === 'Escape') cancel()
}

watch(
  () => props.open,
  async (open) => {
    if (open) {
      window.addEventListener('keydown', onKeydown)
      await nextTick()
      confirmButton.value?.focus()
    } else {
      window.removeEventListener('keydown', onKeydown)
    }
  },
  { immediate: true },
)

onBeforeUnmount(() => window.removeEventListener('keydown', onKeydown))
</script>

<template>
  <Teleport to="body">
    <div v-if="open" class="confirm-dialog-backdrop" @click.self="cancel">
      <div
        class="card confirm-dialog"
        role="alertdialog"
        aria-modal="true"
        aria-labelledby="confirm-dialog-title"
        aria-describedby="confirm-dialog-message"
      >
        <h2 id="confirm-dialog-title" class="confirm-dialog-title">{{ title }}</h2>
        <p id="confirm-dialog-message" class="confirm-dialog-message">{{ message }}</p>
        <div class="confirm-dialog-actions">
          <button type="button" @click="cancel">{{ cancelLabel }}</button>
          <button
            ref="confirmButton"
            type="button"
            :class="danger ? 'danger' : 'primary'"
            @click="emit('confirm')"
          >
            {{ confirmLabel }}
          </button>
        </div>
      </div>
    </div>
  </Teleport>
</template>

<style scoped>
.confirm-dialog-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1100;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background: rgba(15, 23, 42, 0.5);
}

.confirm-dialog {
  width: min(430px, 100%);
  padding: 20px;
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
}

.confirm-dialog-title {
  margin: 0 0 10px;
  font-size: 1.08rem;
}

.confirm-dialog-message {
  margin: 0;
  color: var(--muted);
  line-height: 1.45;
}

.confirm-dialog-actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  margin-top: 20px;
}

@media (max-width: 480px) {
  .confirm-dialog-actions {
    flex-direction: column-reverse;
  }

  .confirm-dialog-actions button {
    width: 100%;
  }
}
</style>
