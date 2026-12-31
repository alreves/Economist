const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})

export function currentMonth() {
  const today = new Date()
  return `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}`
}

export function createPeriod(month = currentMonth()) {
  return { from: month, to: month }
}

export function formatMonth(month) {
  if (!month) return '—'
  const [year, monthNumber] = String(month).split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(monthNumber)) return '—'
  const value = periodFormatter.format(new Date(year, monthNumber - 1, 1))
  return value ? value[0].toUpperCase() + value.slice(1) : value
}

export function formatPeriodSummary(period) {
  if (!period?.from) return 'Период не выбран'
  if (!period.to || period.from === period.to) return formatMonth(period.from)
  return `${formatMonth(period.from)} — ${formatMonth(period.to)}`
}

export function periodQuery(period) {
  return {
    from: period?.from ? `${period.from}-01` : null,
    to: period?.to ? `${period.to}-01` : null,
  }
}

export function readWorkspacePeriod(workspace) {
  const fallback = workspace?.year && workspace?.month
    ? `${workspace.year}-${String(workspace.month).padStart(2, '0')}`
    : null
  const from = workspace?.periodFrom?.slice(0, 7) || fallback
  const to = workspace?.periodTo?.slice(0, 7) || fallback || from
  return { from: from || currentMonth(), to: to || from || currentMonth() }
}
