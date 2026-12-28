<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useFixedDropdownPanel } from '../composables/useFixedDropdownPanel'

const props = defineProps({
  id: {
    type: String,
    default: undefined,
  },
  modelValue: {
    type: [Number, String],
    default: '',
  },
  subdivisions: {
    type: Array,
    default: () => [],
  },
  recentIds: {
    type: Array,
    default: () => [],
  },
  disabledIds: {
    type: Array,
    default: () => [],
  },
  placeholder: {
    type: String,
    default: 'Начните вводить название',
  },
  ariaLabel: {
    type: String,
    default: 'Подразделение',
  },
})

const emit = defineEmits(['update:modelValue', 'change'])

const root = ref(null)
const input = ref(null)
const panel = ref(null)
const open = ref(false)
const query = ref('')
const activeIndex = ref(-1)
const listboxId = `subdivision-options-${Math.random().toString(36).slice(2)}`
const { panelStyle, schedulePosition } = useFixedDropdownPanel({ root, panel, open })

const selected = computed(() =>
  props.subdivisions.find((item) => item.id === Number(props.modelValue)),
)
const disabledSet = computed(() => new Set(props.disabledIds.map(Number)))
const allowed = computed(() =>
  props.subdivisions.filter((item) => !disabledSet.value.has(item.id)),
)
const recentOptions = computed(() => {
  const byId = new Map(props.subdivisions.map((item) => [item.id, item]))
  return props.recentIds
    .map(Number)
    .filter((id) => !disabledSet.value.has(id))
    .map((id) => byId.get(id))
    .filter(Boolean)
    .slice(0, 5)
})
const options = computed(() => {
  const normalizedQuery = query.value.trim().toLocaleLowerCase('ru-RU')
  if (normalizedQuery) {
    return allowed.value.filter((item) =>
      item.name.toLocaleLowerCase('ru-RU').includes(normalizedQuery),
    )
  }

  return recentOptions.value.length
    ? recentOptions.value
    : allowed.value.slice(0, 5)
})
const inputValue = computed(() =>
  open.value && query.value.trim() ? query.value : selected.value?.name ?? '',
)

function openRecent() {
  query.value = ''
  open.value = true
  activeIndex.value = options.value.length ? 0 : -1
  nextTick(() => input.value?.select())
  schedulePosition()
}

function close() {
  open.value = false
  query.value = ''
  activeIndex.value = -1
}

function onFocus() {
  if (!open.value) {
    openRecent()
  }
}

function onInput(event) {
  query.value = event.target.value
  open.value = true
  activeIndex.value = options.value.length ? 0 : -1
  schedulePosition()
}

function select(item) {
  emit('update:modelValue', item.id)
  emit('change', item.id)
  close()
}

function moveActive(delta) {
  if (!options.value.length) {
    activeIndex.value = -1
    return
  }

  activeIndex.value = (activeIndex.value + delta + options.value.length) % options.value.length
}

function onKeydown(event) {
  if (event.key === 'Escape') {
    close()
    input.value?.blur()
    return
  }

  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault()
    if (!open.value) openRecent()
    moveActive(event.key === 'ArrowDown' ? 1 : -1)
    return
  }

  if (event.key === 'Enter' && open.value && activeIndex.value >= 0) {
    event.preventDefault()
    select(options.value[activeIndex.value])
  }
}

function toggle() {
  if (open.value) {
    close()
  } else {
    input.value?.focus()
    nextTick(openRecent)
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

watch(options, (items) => {
  if (open.value) {
    activeIndex.value = items.length ? 0 : -1
    schedulePosition()
  }
})

onMounted(() => document.addEventListener('pointerdown', closeOnOutsideClick))
onBeforeUnmount(() => document.removeEventListener('pointerdown', closeOnOutsideClick))
</script>

<template>
  <div ref="root" class="app-select" @focusout="closeOnFocusOut">
    <input
      ref="input"
      :id="id"
      class="app-select-input searchable-input"
      :value="inputValue"
      :placeholder="placeholder"
      :aria-label="ariaLabel"
      role="combobox"
      aria-autocomplete="list"
      :aria-expanded="open"
      :aria-controls="listboxId"
      :aria-activedescendant="
        open && activeIndex >= 0 ? `${listboxId}-${options[activeIndex]?.id}` : undefined
      "
      autocomplete="off"
      @focus="onFocus"
      @input="onInput"
      @keydown="onKeydown"
    />
    <button
      class="app-select-arrow"
      :class="{ open }"
      type="button"
      tabindex="-1"
      aria-label="Открыть список подразделений"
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
          v-for="(item, index) in options"
          :id="`${listboxId}-${item.id}`"
          :key="item.id"
          class="app-select-option"
          :class="{ active: index === activeIndex }"
          type="button"
          role="option"
          :aria-selected="item.id === Number(modelValue)"
          @mouseenter="activeIndex = index"
          @mousedown.prevent
          @click="select(item)"
        >
          <span>{{ item.name }}</span>
          <i
            v-if="item.id === Number(modelValue)"
            class="fi fi-rr-check app-select-selected"
            aria-hidden="true"
          ></i>
        </button>
        <p v-if="!options.length" class="app-select-empty">Ничего не найдено.</p>
      </div>
    </Transition>
  </Teleport>
</template>
