<script setup>
import { computed } from 'vue'
import { RouterLink, RouterView } from 'vue-router'
import UserMenu from './components/UserMenu.vue'
import { authStore } from './auth/authStore'

const menuItems = [
  { to: '/', label: 'Главная', icon: '📊' },
  { to: '/subdivisions', label: 'Подразделения', icon: '🏢' },
  {
    to: '/subdivision-characteristics',
    label: 'Характеристики',
    icon: '📐',
  },
  { to: '/income-expenses', label: 'Доходы и расходы', icon: '💰' },
  { to: '/income-expenses-register', label: 'Регистр доходов/расходов', icon: '📒' },
  { to: '/income-expenses-items', label: 'Статьи', icon: '🗂️' },
]

const user = computed(() => authStore.user)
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
        <UserMenu :user="user" />
      </div>
    </aside>

    <main class="content">
      <RouterView />
    </main>
  </div>
</template>
