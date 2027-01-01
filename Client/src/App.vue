<script setup>
import { computed, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute } from 'vue-router'
import ActivityCenter from './components/ActivityCenter.vue'
import UserMenu from './components/UserMenu.vue'
import { authStore } from './auth/authStore'

const route = useRoute()

const menuItems = [
  { to: '/', label: 'Главная', icon: 'fi-rr-dashboard' },
  {
    to: '/financial-reports',
    label: 'Финансовые отчёты',
    icon: 'fi-rr-chart-histogram',
  },
]
const organizationLinks = [
  { to: '/subdivisions', label: 'Подразделения', icon: 'fi-rr-building' },
  { to: '/subdivision-characteristics', label: 'Характеристики', icon: 'fi-rr-ruler-triangle' },
]
const expenseLinks = [
  { to: '/income-expenses', label: 'Доходы и расходы', icon: 'fi-rr-money-bill-wave' },
  {
    to: '/conditionally-fixed-expenses',
    label: 'Условно-постоянные расходы',
    icon: 'fi-rr-receipt',
  },
  {
    to: '/subdivision-service-provision',
    label: 'Оказание услуг подразделениям',
    icon: 'fi-rr-handshake',
  },
  {
    to: '/actual-service-quantities',
    label: 'Фактическое количество оказанных услуг',
    icon: 'fi-rr-clipboard-list',
  },
  {
    to: '/service-cost-calculations',
    label: 'Расчёт стоимости услуг',
    icon: 'fi-rr-calculator-money',
  },
  { to: '/income-expenses-items', label: 'Статьи', icon: 'fi-rr-folders' },
]
const registerLinks = [
  {
    to: '/income-expenses-register',
    label: 'Доходы и расходы',
    icon: 'fi-rr-book',
  },
  {
    to: '/actual-service-quantities-register',
    label: 'Полные фактически оказанные услуги',
    icon: 'fi-rr-clipboard-list',
  },
  {
    to: '/expense-distribution-register',
    label: 'Распределение расходов между подразделениями',
    icon: 'fi-rr-handshake',
  },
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
const registersOpen = ref(registerLinks.some((item) => item.to === route.path))
const registersActive = computed(() =>
  registerLinks.some((item) => item.to === route.path),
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
    if (registerLinks.some((item) => item.to === path)) {
      registersOpen.value = true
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
          <i class="fi menu-icon" :class="item.icon" aria-hidden="true"></i>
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
            <i class="fi fi-rr-sitemap menu-icon" aria-hidden="true"></i>
            <span class="menu-group-label">Организация</span>
            <i class="fi fi-rr-angle-small-right menu-group-arrow" aria-hidden="true"></i>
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
                <i class="fi menu-submenu-icon" :class="item.icon" aria-hidden="true"></i>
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
            <i class="fi fi-rr-wallet menu-icon" aria-hidden="true"></i>
            <span class="menu-group-label">Затраты</span>
            <i class="fi fi-rr-angle-small-right menu-group-arrow" aria-hidden="true"></i>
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
                <i class="fi menu-submenu-icon" :class="item.icon" aria-hidden="true"></i>
                <span>{{ item.label }}</span>
              </RouterLink>
            </div>
          </Transition>
        </div>

        <div
          class="menu-group"
          :class="{ open: registersOpen, active: registersActive }"
        >
          <button
            class="menu-item menu-group-toggle"
            type="button"
            title="Регистры"
            aria-label="Регистры"
            :aria-expanded="registersOpen"
            aria-controls="registers-menu"
            @click="registersOpen = !registersOpen"
          >
            <i class="fi fi-rr-book menu-icon" aria-hidden="true"></i>
            <span class="menu-group-label">Регистры</span>
            <i
              class="fi fi-rr-angle-small-right menu-group-arrow"
              aria-hidden="true"
            ></i>
          </button>
          <Transition name="menu-submenu">
            <div v-show="registersOpen" id="registers-menu" class="menu-submenu">
              <RouterLink
                v-for="item in registerLinks"
                :key="item.to"
                :to="item.to"
                class="menu-submenu-item"
                exact-active-class="active"
              >
                <i class="fi menu-submenu-icon" :class="item.icon" aria-hidden="true"></i>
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

    <main class="workspace">
      <header class="topbar">
        <div id="topbar-page-header" class="topbar-page-header-slot"></div>
        <div id="topbar-filter-action" class="topbar-filter-action"></div>
        <ActivityCenter />
      </header>
      <div class="content">
        <RouterView />
      </div>
    </main>
  </div>
</template>
