const periodFormatter = new Intl.DateTimeFormat('ru-RU', {
  month: 'long',
  year: 'numeric',
})
const dateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})

export function localDateString(date = new Date()) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

export function currentMonth() {
  return localDateString().slice(0, 7)
}

export function createPeriod(month = currentMonth()) {
  return /^\d{4}-\d{2}$/.test(month)
    ? { from: `${month}-01`, to: monthEndDate(month) }
    : { from: month, to: month }
}

export function formatDateValue(value) {
  if (!value) return '—'
  const [year, month, day] = String(value).split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(month) || !Number.isFinite(day)) {
    return '—'
  }
  return dateFormatter.format(new Date(year, month - 1, day))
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
  if (!period.to || period.from === period.to) return formatDateValue(period.from)
  return `${formatDateValue(period.from)} — ${formatDateValue(period.to)}`
}

export function periodQuery(period) {
  return {
    from: period?.from || null,
    to: period?.to || null,
  }
}

export function monthEndDate(month) {
  const [year, monthNumber] = String(month || '').split('-').map(Number)
  if (!Number.isFinite(year) || !Number.isFinite(monthNumber)) return localDateString()
  const day = new Date(year, monthNumber, 0).getDate()
  return `${year}-${String(monthNumber).padStart(2, '0')}-${String(day).padStart(2, '0')}`
}

export function readWorkspacePeriod(workspace) {
  const fallbackMonth = workspace?.year && workspace?.month
    ? `${workspace.year}-${String(workspace.month).padStart(2, '0')}`
    : currentMonth()
  const normalize = (value, endOfMonth) => {
    if (/^\d{4}-\d{2}-\d{2}$/.test(String(value || ''))) return value
    if (/^\d{4}-\d{2}$/.test(String(value || ''))) {
      return endOfMonth ? monthEndDate(value) : `${value}-01`
    }
    return endOfMonth ? monthEndDate(fallbackMonth) : `${fallbackMonth}-01`
  }
  const from = normalize(
    workspace?.periodFrom || workspace?.periodStart,
    false,
  )
  const to = normalize(
    workspace?.periodTo || workspace?.periodEnd || workspace?.periodFrom || workspace?.periodStart,
    true,
  )
  return { from, to }
}
