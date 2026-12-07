import type { components } from '@/api/schema'

type RunFigures = components['schemas']['RunFigures']

const dollars = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })
const centsAndBelow = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumSignificantDigits: 2 })
const shortCount = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 })

const counts = new Intl.NumberFormat('en-US')

export function countOf(count: number | string) {
  return counts.format(Number(count))
}

export function dollarsOf(amount: number | string) {
  return dollars.format(Number(amount))
}

export function costOf({ cost, atApiPrices }: Pick<RunFigures, 'cost' | 'atApiPrices'>) {
  const dollarsSpent = Number(cost)
  const amount = dollarsSpent > 0 && dollarsSpent < 0.01 ? centsAndBelow.format(dollarsSpent) : dollars.format(dollarsSpent)
  return `≈ ${amount}${atApiPrices ? ' at API prices' : ''}`
}

export function tokensOf({ models }: Pick<RunFigures, 'models'>) {
  return models.reduce((sum, model) => sum + Number(model.input) + Number(model.output) + Number(model.cacheRead) + Number(model.cacheWritten), 0)
}

export function tokenCountOf(tokens: number) {
  return shortCount.format(tokens)
}

export function durationOf(milliseconds: number | string) {
  const seconds = Math.round(Number(milliseconds) / 1000)
  if (seconds < 60) return `${String(seconds)} s`
  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${String(minutes)} min ${String(seconds % 60)} s`
  return `${String(Math.floor(minutes / 60))} h ${String(minutes % 60)} min`
}
