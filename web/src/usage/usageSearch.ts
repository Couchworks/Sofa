import type { components } from '@/api/schema'

type UsageBreakdown = components['schemas']['UsageBreakdown']

const breakdowns = [
  { value: 'project', label: 'Project', asked: 'Project' },
  { value: 'agent', label: 'Agent', asked: 'Agent' },
  { value: 'runner', label: 'Runner', asked: 'Runner' },
  { value: 'team', label: 'Team', asked: 'Team', forAdminsOnly: true },
  { value: 'vendor', label: 'Vendor', asked: 'Vendor' },
  { value: 'model', label: 'Model', asked: 'Model' },
] as const satisfies { value: string; label: string; asked: UsageBreakdown; forAdminsOnly?: boolean }[]

type BreakdownChoice = (typeof breakdowns)[number]['value']

export type UsageSearch = { month?: string; from?: string; to?: string; by?: BreakdownChoice }

export type Period = { from: string; to: string; month: string | undefined }

const aMonth = /^\d{4}-(0[1-9]|1[0-2])$/
const monthNames = new Intl.DateTimeFormat('en-US', { month: 'long', year: 'numeric', timeZone: 'UTC' })

export function isADay(value: unknown): value is string {
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return false
  const day = new Date(`${value}T00:00:00Z`)
  return !Number.isNaN(day.getTime()) && day.toISOString().startsWith(value)
}

const isAMonth = (value: unknown): value is string => typeof value === 'string' && aMonth.test(value)

export function usageSearchOf(search: Record<string, unknown>): UsageSearch {
  const by = breakdowns.find((breakdown) => breakdown.value === search.by)?.value
  return {
    month: isAMonth(search.month) ? search.month : undefined,
    from: isADay(search.from) ? search.from : undefined,
    to: isADay(search.to) ? search.to : undefined,
    by,
  }
}

export function monthOf(now: Date) {
  return now.toISOString().slice(0, 7)
}

export function periodOf(search: UsageSearch, now: Date): Period {
  if (search.from && search.to) return { from: search.from, to: search.to, month: undefined }
  const month = search.month ?? monthOf(now)
  const [year, number] = month.split('-').map(Number)
  const lastDay = new Date(Date.UTC(year, number, 0)).toISOString().slice(0, 10)
  return { from: `${month}-01`, to: lastDay, month }
}

export function monthNamed(month: string) {
  return monthNames.format(new Date(`${month}-01T00:00:00Z`))
}

export function monthsBefore(now: Date) {
  return Array.from({ length: 12 }, (_, back) => {
    const month = monthOf(new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() - back, 1)))
    return { value: month, label: monthNamed(month) }
  })
}

export function breakdownsFor(isAdmin: boolean) {
  return breakdowns.filter((breakdown) => isAdmin || !('forAdminsOnly' in breakdown))
}

export function breakdownOf(search: UsageSearch) {
  return breakdowns.find((breakdown) => breakdown.value === (search.by ?? 'project'))!
}
