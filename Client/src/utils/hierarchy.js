function collectExcludedIds(items, rootId) {
  const excluded = new Set()
  if (rootId === null || rootId === undefined) return excluded

  const stack = [Number(rootId)]
  while (stack.length) {
    const current = stack.pop()
    if (!Number.isFinite(current) || excluded.has(current)) continue
    excluded.add(current)

    for (const item of items) {
      if (Number(item.parentId) === current) {
        stack.push(Number(item.id))
      }
    }
  }

  return excluded
}

function pathLabel(item, itemsById) {
  const parts = []
  const visited = new Set()
  let current = item

  while (current && !visited.has(current.id)) {
    visited.add(current.id)
    parts.unshift(current.name)
    current = current.parentId === null ? null : itemsById.get(current.parentId)
  }

  return parts.join(' / ')
}

export function buildGroupOptions(items, excludedRootId = null) {
  const itemsById = new Map(items.map((item) => [item.id, item]))
  const excludedIds = collectExcludedIds(items, excludedRootId)

  return items
    .filter((item) => item.isFolder && !excludedIds.has(item.id))
    .map((item) => ({
      value: item.id,
      label: pathLabel(item, itemsById),
    }))
    .sort((a, b) => a.label.localeCompare(b.label, 'ru'))
}
