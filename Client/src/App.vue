<script setup>
import { computed, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'
import UserMenu from './components/UserMenu.vue'
import { authStore } from './auth/authStore'

const route = useRoute()

const menuItems = [
  { to: '/', label: 'Главная', icon: '📊' },
]
const organizationLinks = [
  { to: '/subdivisions', label: 'Подразделения', icon: '🏢' },
  { to: '/subdivision-characteristics', label: 'Характеристики', icon: '📐' },
]
const trailingMenuItems = [
  { to: '/income-expenses', label: 'Доходы и расходы', icon: '💰' },
  { to: '/income-expenses-items', label: 'Статьи', icon: '🗂️' },
  { to: '/subdivision-task-performance', label: 'Выполнение задач', icon: '🤝' },
]

const organizationOpen = ref(
  organizationLinks.some((item) => item.to === route.path),
)
const organizationActive = computed(() =>
  organizationLinks.some((item) => item.to === route.path),
)
const user = computed(() => authStore.user)

watch(
  () => route.path,
  (path) => {
    if (organizationLinks.some((item) => item.to === path)) {
      organizationOpen.value = true
    }
  },
)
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

        <div
          class="menu-group"
          :class="{ open: organizationOpen, active: organizationActive }"
        >
          <button
            class="menu-item menu-group-toggle"
            type="button"
            title="Подразделения и характеристики"
            aria-label="Подразделения и характеристики"
            :aria-expanded="organizationOpen"
            aria-controls="organization-menu"
            @click="organizationOpen = !organizationOpen"
          >
            <span class="menu-icon">🏢</span>
            <span class="menu-group-label">Организация</span>
            <span class="menu-group-arrow" aria-hidden="true">›</span>
          </button>
          <Transition name="menu-submenu">
            <div v-show="organizationOpen" id="organization-menu" class="menu-submenu">
              <RouterLink
                v-for="item in organizationLinks"
                :key="item.to"
                :to="item.to"
                class="menu-submenu-item"
                exact-active-class="active"
              >
                <span class="menu-submenu-icon" aria-hidden="true">{{ item.icon }}</span>
                <span>{{ item.label }}</span>
              </RouterLink>
            </div>
          </Transition>
        </div>

        <RouterLink
          v-for="item in trailingMenuItems"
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
