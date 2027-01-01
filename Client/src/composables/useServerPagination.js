import { reactive } from 'vue'

export function useServerPagination(pageSize = 50) {
  const pagination = reactive({
    page: 1,
    pageSize,
    totalCount: 0,
    totalPages: 0,
    hasPreviousPage: false,
    hasNextPage: false,
  })

  function applyPagination(value) {
    if (!value) return
    pagination.page = Number(value.page) || 1
    pagination.pageSize = Number(value.pageSize) || pageSize
    pagination.totalCount = Number(value.totalCount) || 0
    pagination.totalPages = Number(value.totalPages) || 0
    pagination.hasPreviousPage = Boolean(value.hasPreviousPage)
    pagination.hasNextPage = Boolean(value.hasNextPage)
  }

  function resetPagination() {
    pagination.page = 1
  }

  function setPage(page) {
    const nextPage = Number(page)
    if (!Number.isInteger(nextPage) || nextPage < 1) return false
    if (pagination.totalPages && nextPage > pagination.totalPages) return false
    pagination.page = nextPage
    return true
  }

  return {
    pagination,
    applyPagination,
    resetPagination,
    setPage,
  }
}
