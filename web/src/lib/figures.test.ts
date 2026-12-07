import { expect, test } from 'vitest'
import { costOf, durationOf, tokenCountOf, tokensOf } from './figures'

const spent = (cost: number, atApiPrices: boolean) => ({
  turns: 42,
  durationMs: 252_000,
  cost,
  atApiPrices,
  models: [
    { model: 'claude-opus-5-5', input: 20, output: 8_000, cacheRead: 900_000, cacheWritten: 60_000 },
    { model: 'claude-haiku-5-5', input: 5, output: 100, cacheRead: 0, cacheWritten: 900 },
  ],
})

test('a cost is an estimate, at API prices on a subscription', () => {
  expect(costOf(spent(0.9896, false))).toBe('≈ $0.99')
  expect(costOf(spent(0.9896, true))).toBe('≈ $0.99 at API prices')
  expect(costOf(spent(12.5, false))).toBe('≈ $12.50')
})

test('a cost under a cent keeps its first figures rather than reading as nothing', () => {
  expect(costOf(spent(0.0053, false))).toBe('≈ $0.0053')
  expect(costOf(spent(0, false))).toBe('≈ $0.00')
})

test('tokens add up every kind and every model, shortened', () => {
  expect(tokensOf(spent(1, false))).toBe(969_025)
  expect(tokenCountOf(969_025)).toBe('969K')
  expect(tokenCountOf(1_234_567)).toBe('1.2M')
  expect(tokenCountOf(345)).toBe('345')
})

test('a duration reads in minutes and seconds', () => {
  expect(durationOf(252_000)).toBe('4 min 12 s')
  expect(durationOf(4_200)).toBe('4 s')
  expect(durationOf(3_725_000)).toBe('1 h 2 min')
})
