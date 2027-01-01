import { nextTick, onBeforeUnmount, onMounted, ref } from 'vue'

const GAP = 4
const VIEWPORT_PADDING = 8
const MAX_HEIGHT = 280

export function useFixedDropdownPanel({
  root,
  panel,
  open,
  minWidth = 0,
  maxHeight: configuredMaxHeight = MAX_HEIGHT,
}) {
  const panelStyle = ref({
    left: '0px',
    top: '0px',
    width: '0px',
    maxHeight: `${configuredMaxHeight}px`,
  })

  function updatePosition() {
    const rootElement = root.value
    if (!open.value || !rootElement) return

    const rect = rootElement.getBoundingClientRect()
    const panelHeight = panel.value?.offsetHeight ?? MAX_HEIGHT
    const spaceBelow = Math.max(
      0,
      window.innerHeight - rect.bottom - VIEWPORT_PADDING - GAP,
    )
    const spaceAbove = Math.max(0, rect.top - VIEWPORT_PADDING - GAP)
    const desiredHeight = Math.min(panelHeight, configuredMaxHeight)
    const openUp = spaceBelow < desiredHeight && spaceAbove > spaceBelow
    const availableHeight = openUp ? spaceAbove : spaceBelow
    const maxHeight = Math.max(
      80,
      Math.min(configuredMaxHeight, availableHeight),
    )
    const visibleHeight = Math.min(panelHeight, maxHeight)
    const top = openUp ? rect.top - GAP - visibleHeight : rect.bottom + GAP
    const width = Math.min(
      Math.max(minWidth, rect.width),
      window.innerWidth - VIEWPORT_PADDING * 2,
    )
    const left = Math.min(
      Math.max(VIEWPORT_PADDING, rect.left),
      Math.max(VIEWPORT_PADDING, window.innerWidth - width - VIEWPORT_PADDING),
    )

    panelStyle.value = {
      left: `${left}px`,
      top: `${Math.max(VIEWPORT_PADDING, top)}px`,
      width: `${width}px`,
      maxHeight: `${maxHeight}px`,
    }
  }

  function schedulePosition() {
    nextTick(updatePosition)
  }

  function handleViewportChange(event) {
    if (!open.value) return
    if (event?.type === 'scroll' && panel.value?.contains(event.target)) return
    updatePosition()
  }

  onMounted(() => {
    window.addEventListener('resize', updatePosition, { passive: true })
    window.addEventListener('scroll', handleViewportChange, true)
  })
  onBeforeUnmount(() => {
    window.removeEventListener('resize', updatePosition)
    window.removeEventListener('scroll', handleViewportChange, true)
  })

  return {
    panelStyle,
    schedulePosition,
    updatePosition,
  }
}
