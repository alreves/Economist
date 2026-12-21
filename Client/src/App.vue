<script setup>
import { computed, onMounted } from 'vue'
import { RouterLink, RouterView } from 'vue-router'
import LoginPopup from './components/LoginPopup.vue'
import { authStore, loadAuth, isAuthenticated } from './auth/authStore'

const menuItems = [
  { to: '/', label: 'Dashboard', icon: '📊' },
  { to: '/subdivisions', label: 'Subdivisions', icon: '🏢' },
  { to: '/income-expenses-items', label: 'Income / Expenses', icon: '💶' },
]

const user = computed(() => (isAuthenticated() ? authStore.user : null))

onMounted(() => {
  loadAuth()
})
</script>

<template>
  <div class="app">
    <aside class="sidebar">
      <div class="brand">Economist</div>
      <nav class="menu">
        <RouterLink
          v-for="item in menuItems"
          :key="item.to"
          :to="item.to"
          class="menu-item"
          exact-active-class="active"
        >
          <span class="menu-icon">{{ item.icon }}</span>
          <span>{{ item.label }}</span>
        </RouterLink>
      </nav>

      <div class="sidebar-footer">
        <LoginPopup :user="user" />
      </div>
    </aside>

    <main class="content">
      <RouterView />
    </main>
  </div>
</template>
