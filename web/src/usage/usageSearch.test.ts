import { expect, test } from 'vitest'
import { breakdownsFor, monthsBefore, periodOf, usageSearchOf } from './usageSearch'

const lateOnDecember7InBrazil = new Date('2026-12-07T23:30:00-03:00')

test('an address with nothing in it is this month in UTC, by Project', () => {
  const search = usageSearchOf({})

  expect(search).toEqual({ month: undefined, from: undefined, to: undefined, by: undefined })
  expect(periodOf(search, lateOnDecember7InBrazil)).toEqual({ from: '2026-12-01', to: '2026-12-31', month: '2026-12' })
})

test('a month in the address is that month, its last day included', () => {
  expect(periodOf(usageSearchOf({ month: '2028-02' }), lateOnDecember7InBrazil)).toEqual({ from: '2028-02-01', to: '2028-02-29', month: '2028-02' })
})

test('a range in the address is that range, whatever month it names', () => {
  expect(periodOf(usageSearchOf({ month: '2026-10', from: '2026-11-20', to: '2026-12-03' }), lateOnDecember7InBrazil)).toEqual({
    from: '2026-11-20',
    to: '2026-12-03',
    month: undefined,
  })
})

test("an address's period and breakdown are read back, and anything else in it is dropped", () => {
  expect(usageSearchOf({ month: '2026-11', by: 'agent', other: 'x' })).toEqual({ month: '2026-11', from: undefined, to: undefined, by: 'agent' })
  expect(usageSearchOf({ month: 'November', from: '2026-13-01', to: 'soon', by: 'colour' })).toEqual({ month: undefined, from: undefined, to: undefined, by: undefined })
})

test('the months offered are this one and the eleven before it, newest first', () => {
  const months = monthsBefore(lateOnDecember7InBrazil)

  expect(months).toHaveLength(12)
  expect(months.slice(0, 2)).toEqual([
    { value: '2026-12', label: 'December 2026' },
    { value: '2026-11', label: 'November 2026' },
  ])
  expect(months.at(-1)).toEqual({ value: '2026-01', label: 'January 2026' })
})

test('a User breaks Usage down by Project, Agent, Runner, vendor or model, and an Admin by Team too', () => {
  expect(breakdownsFor(false).map((breakdown) => breakdown.value)).toEqual(['project', 'agent', 'runner', 'vendor', 'model'])
  expect(breakdownsFor(true).map((breakdown) => breakdown.value)).toEqual(['project', 'agent', 'runner', 'team', 'vendor', 'model'])
  expect(usageSearchOf({ by: 'model' }).by).toBe('model')
})
