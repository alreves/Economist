<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'

const props = defineProps({
  id: {
    type: String,
    default: undefined,
  },
  modelValue: {
    type: [Number, String, Boolean],
    default: '',
  },
  options: {
    type: Array,
    default: () => [],
  },
  placeholder: {
    type: String,
    default: 'Выберите значение',
  },
  emptyLabel: {
    type: String,
    default: '',
  },
  ariaLabel: {
    type: String,
    default: 'Выпадающий список',
  },
  disabled: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['update:modelValue', 'change'])

const root = ref(null)
const input = ref(null)
const panel = ref(null)
const open = ref(false)
const activeIndex = ref(-1)
const listboxId = `select-options-${Math.random().toString(36).slice(2)}`
const { panelStyle, schedulePosition } = useFixedDropdownPanel({ root, panel, open })

const allOptions = computed(() => {
  const items = props.options.map((item) => ({
    value: item.value,
    label: item.label,
    disabled: Boolean(item.disabled),
  }))
  if (props.emptyLabel) {
    items.unshift({ value: '', label: props.emptyLabel, disabled: false })
  }
  return items
})
const selected = computed(() =>
  allOptions.value.find((item) => String(item.value) === String(props.modelValue)),
)
const displayLabel = computed(() => selected.value?.label || props.placeholder)

function openList() {
  if (props.disabled) return
  open.value = true
  const selectedIndex = allOptions.value.findIndex(
    (item) => !item.disabled && String(item.value) === String(props.modelValue),
  )
  activeIndex.value = selectedIndex >= 0 ? selectedIndex : firstEnabledIndex()
  schedulePosition()
}

function close() {
  open.value = false
  activeIndex.value = -1
}

function firstEnabledIndex() {
  return allOptions.value.findIndex((item) => !item.disabled)
}

function selectOption(item) {
  if (item.disabled) return
  emit('update:modelValue', item.value)
  emit('change', item.value)
  close()
}

function moveActive(delta) {
  if (!allOptions.value.length) return

  let next = activeIndex.value
  for (let attempts = 0; attempts < allOptions.value.length; attempts += 1) {
    next = (next + delta + allOptions.value.length) % allOptions.value.length
    if (!allOptions.value[next].disabled) {
      activeIndex.value = next
      return
    }
  }
}

function onKeydown(event) {
  if (event.key === 'Escape') {
    close()
    return
  }

  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault()
    if (!open.value) openList()
    else moveActive(event.key === 'ArrowDown' ? 1 : -1)
    return
  }

  if (event.key === 'Enter' || event.key === ' ') {
    event.preventDefault()
    if (!open.value) {
      openList()
    } else if (activeIndex.value >= 0) {
      selectOption(allOptions.value[activeIndex.value])
    }
  }
}

function toggle() {
  if (open.value) close()
  else {
    input.value?.focus()
    nextTick(openList)
  }
}

function isOwnedTarget(target) {
  return root.value?.contains(target) || panel.value?.contains(target)
}

function closeOnOutsideClick(event) {
  if (!isOwnedTarget(event.target)) {
    close()
  }
}

function closeOnFocusOut(event) {
  if (!isOwnedTarget(event.relatedTarget)) {
    close()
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
  <div ref="root" class="app-select" :class="{ disabled }" @focusout="closeOnFocusOut">
    <input
      :id="id"
      ref="input"
      class="app-select-input"
      :value="displayLabel"
      :aria-label="ariaLabel"
      :disabled="disabled"
      role="combobox"
      :aria-expanded="open"
      :aria-controls="listboxId"
      :aria-activedescendant="
        open && activeIndex >= 0 ? `${listboxId}-${activeIndex}` : undefined
      "
      aria-haspopup="listbox"
      readonly
      @click="toggle"
      @keydown="onKeydown"
    />
    <button
      class="app-select-arrow"
      :class="{ open }"
      type="button"
      tabindex="-1"
      :disabled="disabled"
      aria-label="Открыть список"
      @click="toggle"
    >
      <i class="fi fi-rr-angle-small-down" aria-hidden="true"></i>
    </button>
  </div>

  <Teleport to="body">
    <Transition name="app-select-options">
      <div
        v-if="open"
        :id="listboxId"
        ref="panel"
        class="app-select-panel"
        :style="panelStyle"
        role="listbox"
      >
        <button
          v-for="(item, index) in allOptions"
          :id="`${listboxId}-${index}`"
          :key="String(item.value)"
          class="app-select-option"
          :class="{ active: index === activeIndex, disabled: item.disabled }"
          type="button"
          role="option"
          :aria-selected="String(item.value) === String(modelValue)"
          :disabled="item.disabled"
          @mouseenter="!item.disabled && (activeIndex = index)"
          @mousedown.prevent
          @click="selectOption(item)"
        >
          <span>{{ item.label }}</span>
          <i
            v-if="!item.disabled && String(item.value) === String(modelValue)"
            class="fi fi-rr-check app-select-selected"
            aria-hidden="true"
          ></i>
        </button>
      </div>
    </Transition>
  </Teleport>
</template>
