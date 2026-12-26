import { ensureUserSettingsLoaded, getCachedUserSetting, saveUserSetting } from '../settings/userSettingsStore'

const SETTING_PREFIX = 'popup-size.'
const RESIZE_ZONE = 28

function normalizeSize(size) {
  if (
    Number.isFinite(size?.width)
    && Number.isFinite(size?.height)
    && size.width > 0
    && size.height > 0
  ) {
    return {
      width: Math.round(size.width),
      height: Math.round(size.height),
    }
  }

  return null
}

function applySize(element, size) {
  const normalized = normalizeSize(size)
  if (!normalized) return

  element.style.width = `${normalized.width}px`
  element.style.height = `${normalized.height}px`
}

function currentSize(element) {
  const rect = element.getBoundingClientRect()
  return normalizeSize({ width: rect.width, height: rect.height })
}

export const resizePersist = {
  mounted(element, binding) {
    const popupType = typeof binding.value === 'string' ? binding.value : ''
    if (!popupType) return

    const settingKey = `${SETTING_PREFIX}${popupType}`
    let disposed = false
    let resizing = false
    let moved = false
    let startX = 0
    let startY = 0

    const cachedSize = getCachedUserSetting(settingKey)
    if (cachedSize) {
      applySize(element, cachedSize)
    } else {
      ensureUserSettingsLoaded()
        .then(() => {
          if (!disposed && !moved) {
            applySize(element, getCachedUserSetting(settingKey))
          }
        })
        .catch(() => {
          // user settings are optional for opening the popup
        })
    }

    const resizeObserver = new ResizeObserver(() => {
      if (resizing) moved = true
    })

    const onPointerMove = (event) => {
      if (!resizing) return
      if (Math.abs(event.clientX - startX) > 2 || Math.abs(event.clientY - startY) > 2) {
        moved = true
      }
    }

    const finishResize = () => {
      if (!resizing) return
      resizing = false
      window.removeEventListener('pointermove', onPointerMove)
      window.removeEventListener('pointerup', finishResize)
      window.removeEventListener('pointercancel', finishResize)

      if (!moved) return
      const size = currentSize(element)
      if (size) {
        void saveUserSetting(settingKey, size).catch(() => {
          // resizing remains usable even if the preference cannot be saved
        })
      }
    }

    const startResize = (event) => {
      if (event.button !== 0) return
      const rect = element.getBoundingClientRect()
      const inResizeZone =
        event.clientX >= rect.right - RESIZE_ZONE
        && event.clientY >= rect.bottom - RESIZE_ZONE
      if (!inResizeZone) return

      resizing = true
      moved = false
      startX = event.clientX
      startY = event.clientY
      window.addEventListener('pointermove', onPointerMove)
      window.addEventListener('pointerup', finishResize)
      window.addEventListener('pointercancel', finishResize)
    }

    element.addEventListener('pointerdown', startResize)
    resizeObserver.observe(element)
    element.__resizePersist = () => {
      disposed = true
      finishResize()
      element.removeEventListener('pointerdown', startResize)
      resizeObserver.disconnect()
    }
  },

  beforeUnmount(element) {
    element.__resizePersist?.()
    delete element.__resizePersist
  },
}
