import { reactive } from 'vue'
import { userSettingsApi } from '../api/userSettings'

const values = reactive({})
let loaded = false
let loadingPromise = null

export function getCachedUserSetting(key) {
  return values[key]
}

export function ensureUserSettingsLoaded() {
  if (loaded) return Promise.resolve(values)
  if (loadingPromise) return loadingPromise

  loadingPromise = userSettingsApi
    .getAll()
    .then((settings) => {
      for (const key of Object.keys(values)) delete values[key]
      Object.assign(values, settings)
      loaded = true
      return values
    })
    .finally(() => {
      loadingPromise = null
    })

  return loadingPromise
}

export async function saveUserSetting(key, value) {
  const existed = Object.prototype.hasOwnProperty.call(values, key)
  const previous = values[key]
  values[key] = value

  try {
    const saved = await userSettingsApi.set(key, value)
    values[key] = saved
    return saved
  } catch (error) {
    if (existed) values[key] = previous
    else delete values[key]
    throw error
  }
}
