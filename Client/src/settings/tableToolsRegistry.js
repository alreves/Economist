import { reactive } from 'vue'

const controllers = reactive(new Map())
const hosts = reactive(new Set())

export function registerTableToolsController(controller) {
  controllers.set(controller.tableId, controller)
}

export function unregisterTableToolsController(tableId) {
  controllers.delete(tableId)
}

export function getTableToolsController(tableId) {
  return tableId ? controllers.get(tableId) || null : null
}

export function registerTableToolsHost(tableId) {
  if (tableId) hosts.add(tableId)
}

export function unregisterTableToolsHost(tableId) {
  if (tableId) hosts.delete(tableId)
}

export function hasTableToolsHost(tableId) {
  return Boolean(tableId && hosts.has(tableId))
}
