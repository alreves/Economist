<script setup>
import { RouterLink, RouterView } from 'vue-router'

const menuItems = [
  { to: '/', label: 'Dashboard', icon: '📊' },
  { to: '/subdivisions', label: 'Subdivisions', icon: '🏢' },
]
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
    </aside>

    <main class="content">
      <RouterView />
    </main>
  </div>
</template>

