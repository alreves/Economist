import { createApp } from 'vue'
import App from './App.vue'
import router from './router'
import './styles/main.css'
import { initializeAuth, redirectToLogin } from './auth/authStore'

const appRoot = document.getElementById('app')

initializeAuth()
  .then((authenticated) => {
    if (!authenticated) {
      redirectToLogin()
      return
    }

    createApp(App).use(router).mount(appRoot)
  })
  .catch(() => {
    const message = document.createElement('p')
    message.className = 'auth-startup-message'
    message.textContent = 'Не удалось проверить сессию. Повторите попытку позже.'
    appRoot.replaceChildren(message)
  })
