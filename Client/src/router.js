import { createRouter, createWebHistory } from 'vue-router'
import HomeView from './views/HomeView.vue'
import SubdivisionsView from './views/SubdivisionsView.vue'
import IncomeExpensesItemsView from './views/IncomeExpensesItemsView.vue'
import { isAuthenticated, redirectToLogin } from './auth/authStore'

const routes = [
  { path: '/', name: 'home', component: HomeView, meta: { title: 'Dashboard' } },
  {
    path: '/subdivisions',
    name: 'subdivisions',
    component: SubdivisionsView,
    meta: { title: 'Подразделения' },
  },
  {
    path: '/income-expenses-items',
    name: 'income-expenses-items',
    component: IncomeExpensesItemsView,
    meta: { title: 'Income / Expenses' },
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
