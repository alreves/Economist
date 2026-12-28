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
const expenseLinks = [
  { to: '/income-expenses', label: 'Доходы и расходы', icon: '💰' },
  {
    to: '/income-expenses-register',
    label: 'Регистр доходов и расходов',
    icon: '📒',
  },
  {
    to: '/conditionally-fixed-expenses',
    label: 'Условно-постоянные расходы',
    icon: '🧾',
  },
  {
    to: '/subdivision-service-provision',
    label: 'Оказание услуг подразделениям',
    icon: '🤝',
  },
  { to: '/income-expenses-items', label: 'Статьи', icon: '🗂️' },
]

const organizationOpen = ref(
  organizationLinks.some((item) => item.to === route.path),
)
const organizationActive = computed(() =>
  organizationLinks.some((item) => item.to === route.path),
)
const expenseOpen = ref(expenseLinks.some((item) => item.to === route.path))
const expenseActive = computed(() =>
  expenseLinks.some((item) => item.to === route.path),
)
const user = computed(() => authStore.user)

watch(
  () => route.path,
  (path) => {
    if (organizationLinks.some((item) => item.to === path)) {
      organizationOpen.value = true
    }
    if (expenseLinks.some((item) => item.to === path)) {
      expenseOpen.value = true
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

        <div class="menu-group" :class="{ open: expenseOpen, active: expenseActive }">
          <button
            class="menu-item menu-group-toggle"
            type="button"
            title="Доходы, расходы и оказание услуг"
            aria-label="Доходы, расходы и оказание услуг"
            :aria-expanded="expenseOpen"
            aria-controls="expenses-menu"
            @click="expenseOpen = !expenseOpen"
          >
            <span class="menu-icon">💰</span>
            <span class="menu-group-label">Затраты</span>
            <span class="menu-group-arrow" aria-hidden="true">›</span>
          </button>
          <Transition name="menu-submenu">
            <div v-show="expenseOpen" id="expenses-menu" class="menu-submenu">
              <RouterLink
                v-for="item in expenseLinks"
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
