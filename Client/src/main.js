import { createApp } from 'vue'
import App from './App.vue'
import DataTableTools from './components/DataTableTools.vue'
import TablePagination from './components/TablePagination.vue'
import router from './router'
import '@flaticon/flaticon-uicons/css/regular/rounded.css'
import './styles/main.css'
import { initializeAuth, redirectToLogin } from './auth/authStore'
import { resizePersist } from './directives/resizePersist'
import { ensureUserSettingsLoaded } from './settings/userSettingsStore'
import { initializePeriodFilter } from './settings/periodFilterStore'

const appRoot = document.getElementById('app')

initializeAuth()
  .then(async (authenticated) => {
    if (!authenticated) {
      redirectToLogin()
      return
    }

    await ensureUserSettingsLoaded().catch(() => {
      // application remains available even if settings cannot be loaded
    })
    initializePeriodFilter()
    createApp(App)
      .use(router)
      .component('DataTableTools', DataTableTools)
      .component('TablePagination', TablePagination)
      .directive('resize-persist', resizePersist)
      .mount(appRoot)
  })
  .catch(() => {
    const message = document.createElement('p')
    message.className = 'auth-startup-message'
    message.textContent = 'Не удалось проверить сессию. Повторите попытку позже.'
    appRoot.replaceChildren(message)
  })
