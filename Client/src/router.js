import { createRouter, createWebHistory } from 'vue-router'
import HomeView from './views/HomeView.vue'
import SubdivisionsView from './views/SubdivisionsView.vue'
import IncomeExpensesItemsView from './views/IncomeExpensesItemsView.vue'

const routes = [
  { path: '/', name: 'home', component: HomeView, meta: { title: 'Dashboard' } },
  {
    path: '/subdivisions',
    name: 'subdivisions',
    component: SubdivisionsView,
    meta: { title: 'Subdivisions' },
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

router.afterEach((to) => {
  document.title = to.meta?.title ? `Economist — ${to.meta.title}` : 'Economist'
})

export default router
