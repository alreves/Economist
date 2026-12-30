import { createRouter, createWebHistory } from 'vue-router'
import HomeView from './views/HomeView.vue'
import SubdivisionsView from './views/SubdivisionsView.vue'
import SubdivisionCharacteristicsView from './views/SubdivisionCharacteristicsView.vue'
import IncomeExpensesItemsView from './views/IncomeExpensesItemsView.vue'
import IncomeExpensesView from './views/IncomeExpensesView.vue'
import IncomeExpensesRegisterView from './views/IncomeExpensesRegisterView.vue'
import ServiceProvisionView from './views/ServiceProvisionView.vue'
import ConditionallyFixedExpensesView from './views/ConditionallyFixedExpensesView.vue'
import ActualServiceQuantitiesView from './views/ActualServiceQuantitiesView.vue'
import ActualServiceQuantitiesRegisterView from './views/ActualServiceQuantitiesRegisterView.vue'
import ExpenseDistributionRegisterView from './views/ExpenseDistributionRegisterView.vue'
import ServiceCostCalculationsView from './views/ServiceCostCalculationsView.vue'
import FinancialReportsView from './views/FinancialReportsView.vue'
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
    name: 'income-expenses-register',
    component: IncomeExpensesRegisterView,
    meta: { title: 'Регистр доходов и расходов' },
  },
  {
    path: '/income-expenses-items',
    name: 'income-expenses-items',
    component: IncomeExpensesItemsView,
    meta: { title: 'Статьи доходов и расходов' },
  },
  {
    path: '/subdivision-service-provision',
    name: 'subdivision-service-provision',
    component: ServiceProvisionView,
    meta: { title: 'Оказание услуг подразделениям' },
  },
  {
    path: '/actual-service-quantities',
    name: 'actual-service-quantities',
    component: ActualServiceQuantitiesView,
    meta: { title: 'Фактическое количество оказанных услуг' },
  },
  {
    path: '/actual-service-quantities-register',
    name: 'actual-service-quantities-register',
    component: ActualServiceQuantitiesRegisterView,
    meta: { title: 'Полные фактически оказанные услуги' },
  },
  {
    path: '/expense-distribution-register',
    name: 'expense-distribution-register',
    component: ExpenseDistributionRegisterView,
    meta: { title: 'Распределение расходов между подразделениями' },
  },
  {
    path: '/service-cost-calculations',
    name: 'service-cost-calculations',
    component: ServiceCostCalculationsView,
    meta: { title: 'Расчёт стоимости услуг' },
  },
  {
    path: '/financial-reports',
    name: 'financial-reports',
    component: FinancialReportsView,
    meta: { title: 'Финансовые отчёты' },
  },
  {
    path: '/conditionally-fixed-expenses',
    name: 'conditionally-fixed-expenses',
    component: ConditionallyFixedExpensesView,
    meta: { title: 'Условно-постоянные расходы' },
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
