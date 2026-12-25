import { createRouter, createWebHistory } from 'vue-router'
import HomeView from './views/HomeView.vue'
import SubdivisionsView from './views/SubdivisionsView.vue'
import SubdivisionCharacteristicsView from './views/SubdivisionCharacteristicsView.vue'
import IncomeExpensesItemsView from './views/IncomeExpensesItemsView.vue'
import IncomeExpensesView from './views/IncomeExpensesView.vue'
import SubdivisionTaskPerformanceView from './views/SubdivisionTaskPerformanceView.vue'
import { isAuthenticated, redirectToLogin } from './auth/authStore'

const routes = [
  { path: '/', name: 'home', component: HomeView, meta: { title: 'Главная' } },
  {
    path: '/subdivisions',
    name: 'subdivisions',
    component: SubdivisionsView,
    meta: { title: 'Подразделения' },
  },
  {
    path: '/subdivision-characteristics',
    name: 'subdivision-characteristics',
    component: SubdivisionCharacteristicsView,
    meta: { title: 'Характеристики подразделений' },
  },
  {
    path: '/income-expenses',
    alias: '/income-expenses-records',
    name: 'income-expenses',
    component: IncomeExpensesView,
    meta: { title: 'Доходы и расходы' },
  },
  {
    path: '/income-expenses-register',
    redirect: (to) => ({
      path: '/income-expenses',
      query: { ...to.query, tab: 'register' },
    }),
  },
  {
    path: '/income-expenses-items',
    name: 'income-expenses-items',
    component: IncomeExpensesItemsView,
    meta: { title: 'Статьи доходов и расходов' },
  },
  {
    path: '/subdivision-task-performance',
    name: 'subdivision-task-performance',
    component: SubdivisionTaskPerformanceView,
    meta: { title: 'Выполнение задач' },
  },
  { path: '/:pathMatch(.*)*', redirect: '/' },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
})

router.beforeEach((to) => {
  if (isAuthenticated()) return true

  redirectToLogin(to.fullPath)
  return false
})

router.afterEach((to) => {
  document.title = to.meta?.title ? `Economist — ${to.meta.title}` : 'Economist'
})

export default router
