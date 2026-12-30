import { authStore, invalidateSession } from '../auth/authStore'

const INCOME_EXPENSES_WORKSPACES = '/income-expenses-api/api/workspaces'
const ORGANIZATION_WORKSPACES = '/organization-api/api/workspaces'
const ARTICLES_WORKSPACES = '/articles-api/api/workspaces'
const FIXED_EXPENSES_WORKSPACES = '/fixed-expenses-api/api/workspaces'
const REGISTER_WORKSPACES = '/register-api/api/workspaces'
const SERVICE_PROVISION_WORKSPACES = '/service-provision-api/api/workspaces'
const ACTUAL_SERVICE_QUANTITIES_WORKSPACES =
  '/actual-service-quantities-api/api/workspaces'
const ACTUAL_SERVICE_QUANTITIES_REGISTER_WORKSPACES =
  '/actual-service-quantities-register-api/api/workspaces'
const EXPENSE_DISTRIBUTION_REGISTER_WORKSPACES =
  '/expense-distribution-register-api/api/workspaces'
const SERVICE_COST_CALCULATIONS_WORKSPACES =
  '/service-cost-calculations-api/api/workspaces'
const FINANCIAL_REPORTS_WORKSPACES =
  '/financial-reports-api/api/workspaces'

async function get(baseUrl, path, params = {}) {
  const query = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    if (value !== null && value !== undefined && value !== '') {
      query.set(key, value)
    }
  }
  const suffix = query.toString() ? `?${query.toString()}` : ''
  const token = authStore.accessToken
  const response = await fetch(`${baseUrl}/${path}${suffix}`, {
    headers: token ? { Authorization: `Bearer ${token}` } : {},
  })

  if (response.status === 401) {
    invalidateSession()
    throw new Error('Требуется авторизация. Войдите снова.')
  }

  if (!response.ok) {
    let message = `Ошибка запроса (код ${response.status})`
    try {
      const body = await response.json()
      if (body && body.errors) {
        message = Object.values(body.errors).flat().join(' ')
      } else if (body && body.error) {
        message = body.error
      }
    } catch {
      // keep the status message
    }
    throw new Error(message)
  }

  return response.json()
}

export const uiWorkspacesApi = {
  getSubdivisionHierarchy(parentId = null) {
    return get(ORGANIZATION_WORKSPACES, 'subdivision-hierarchy', { parentId })
  },

  getIncomeExpensesItems(parentId = null) {
    return get(ARTICLES_WORKSPACES, 'income-expenses-items', { parentId })
  },

  getIncomeExpenses(year, month, subdivisionId = null, sortBy = null, sortDirection = null) {
    return get(INCOME_EXPENSES_WORKSPACES, 'income-expenses', {
      year,
      month,
      subdivisionId,
      sortBy,
      sortDirection,
    })
  },

  getIncomeExpensesForm(id = null, typeId = null, operationDate = null) {
    return get(INCOME_EXPENSES_WORKSPACES, 'income-expenses/form', {
      id,
      typeId,
      operationDate,
    })
  },

  getIncomeExpensesRegister(
    year,
    month,
    subdivisionId = null,
    sortBy = null,
    sortDirection = null,
  ) {
    return get(REGISTER_WORKSPACES, 'income-expenses-register', {
      year,
      month,
      subdivisionId,
      sortBy,
      sortDirection,
    })
  },

  getSubdivisionCharacteristics(
    asOfDate,
    subdivisionId = null,
    characteristicId = null,
    history = false,
    sortBy = null,
    sortDirection = null,
    registerSortBy = null,
    registerSortDirection = null,
  ) {
    return get(ORGANIZATION_WORKSPACES, 'subdivision-characteristics', {
      asOfDate,
      subdivisionId,
      characteristicId,
      history: history ? 'true' : null,
      sortBy,
      sortDirection,
      registerSortBy,
      registerSortDirection,
    })
  },

  getSubdivisionCharacteristicDocumentForm(id = null, effectiveDate = null) {
    return get(ORGANIZATION_WORKSPACES, 'subdivision-characteristics/documents/form', {
      id,
      effectiveDate,
    })
  },

  getServiceProvision(year, month, sortBy = null, sortDirection = null) {
    return get(SERVICE_PROVISION_WORKSPACES, 'subdivision-service-provision', {
      year,
      month,
      sortBy,
      sortDirection,
    })
  },

  getServiceProvisionForm(id = null, periodMonth = null) {
    return get(SERVICE_PROVISION_WORKSPACES, 'subdivision-service-provision/form', {
      id,
      periodMonth,
    })
  },

  getActualServiceQuantities(
    year,
    month,
    serviceParentId = null,
    sortBy = null,
    sortDirection = null,
  ) {
    return get(ACTUAL_SERVICE_QUANTITIES_WORKSPACES, 'actual-service-quantities', {
      year,
      month,
      serviceParentId,
      sortBy,
      sortDirection,
    })
  },

  getActualServiceQuantitiesForm(id = null, periodMonth = null) {
    return get(ACTUAL_SERVICE_QUANTITIES_WORKSPACES, 'actual-service-quantities/form', {
      id,
      periodMonth,
    })
  },

  getActualServiceQuantitiesRegister(
    year,
    month,
    sortBy = null,
    sortDirection = null,
  ) {
    return get(ACTUAL_SERVICE_QUANTITIES_REGISTER_WORKSPACES, 'actual-service-quantities-register', {
      year,
      month,
      sortBy,
      sortDirection,
    })
  },

  getExpenseDistributionRegister(year, month, sortBy = null, sortDirection = null) {
    return get(EXPENSE_DISTRIBUTION_REGISTER_WORKSPACES, 'expense-distribution-register', {
      year,
      month,
      sortBy,
      sortDirection,
    })
  },

  getServiceCostCalculations(year, month) {
    return get(SERVICE_COST_CALCULATIONS_WORKSPACES, 'service-cost-calculations', {
      year,
      month,
    })
  },

  getServiceCostCalculationForm(id = null, periodMonth = null) {
    return get(SERVICE_COST_CALCULATIONS_WORKSPACES, 'service-cost-calculations/form', {
      id,
      periodMonth,
    })
  },

  getFinancialReports(year, month) {
    return get(FINANCIAL_REPORTS_WORKSPACES, 'financial-reports', {
      year,
      month,
    })
  },

  getConditionallyFixedExpenses(year, month, sortBy = null, sortDirection = null) {
    return get(FIXED_EXPENSES_WORKSPACES, 'conditionally-fixed-expenses', {
      year,
      month,
      sortBy,
      sortDirection,
    })
  },

  getConditionallyFixedExpenseForm(id = null, operationDate = null) {
    return get(FIXED_EXPENSES_WORKSPACES, 'conditionally-fixed-expenses/form', {
      id,
      operationDate,
    })
  },
}
