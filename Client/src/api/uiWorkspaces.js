import { authStore, invalidateSession } from '../auth/authStore'

const INCOME_EXPENSES_WORKSPACES = '/income-expenses-api/api/workspaces'
const ORGANIZATION_WORKSPACES = '/organization-api/api/workspaces'
const ARTICLES_WORKSPACES = '/articles-api/api/workspaces'
const FIXED_EXPENSES_WORKSPACES = '/fixed-expenses-api/api/workspaces'
const REGISTER_WORKSPACES = '/register-api/api/workspaces'
const TASK_PERFORMANCE_WORKSPACES = '/task-performance-api/api/workspaces'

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

  getIncomeExpenses(year, month, subdivisionId = null) {
    return get(INCOME_EXPENSES_WORKSPACES, 'income-expenses', { year, month, subdivisionId })
  },

  getIncomeExpensesForm(id = null, typeId = null, operationDate = null) {
    return get(INCOME_EXPENSES_WORKSPACES, 'income-expenses/form', {
      id,
      typeId,
      operationDate,
    })
  },

  getIncomeExpensesRegister(year, month, subdivisionId = null) {
    return get(REGISTER_WORKSPACES, 'income-expenses-register', {
      year,
      month,
      subdivisionId,
    })
  },

  getSubdivisionCharacteristics(asOfDate, subdivisionId = null, characteristicId = null, history = false) {
    return get(ORGANIZATION_WORKSPACES, 'subdivision-characteristics', {
      asOfDate,
      subdivisionId,
      characteristicId,
      history: history ? 'true' : null,
    })
  },

  getSubdivisionCharacteristicDocumentForm(id = null, effectiveDate = null) {
    return get(ORGANIZATION_WORKSPACES, 'subdivision-characteristics/documents/form', {
      id,
      effectiveDate,
    })
  },

  getSubdivisionTaskPerformance(year, month) {
    return get(TASK_PERFORMANCE_WORKSPACES, 'subdivision-task-performance', { year, month })
  },

  getSubdivisionTaskPerformanceForm(id = null, periodMonth = null) {
    return get(TASK_PERFORMANCE_WORKSPACES, 'subdivision-task-performance/form', {
      id,
      periodMonth,
    })
  },

  getConditionallyFixedExpenses(year, month) {
    return get(FIXED_EXPENSES_WORKSPACES, 'conditionally-fixed-expenses', { year, month })
  },

  getConditionallyFixedExpenseForm(id = null, operationDate = null) {
    return get(FIXED_EXPENSES_WORKSPACES, 'conditionally-fixed-expenses/form', {
      id,
      operationDate,
    })
  },
}
