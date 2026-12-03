import { expect, test } from 'vitest'
import { sinceOf } from './moments'

const now = Date.parse('2026-12-03T12:00:00Z')

test('how long ago something happened reads in minutes, then hours, then days', () => {
  expect(sinceOf('2026-12-03T11:55:00Z', now)).toMatch(/5 minutes ago/)
  expect(sinceOf('2026-12-03T09:00:00Z', now)).toMatch(/3 hours ago/)
  expect(sinceOf('2026-11-30T12:00:00Z', now)).toMatch(/3 days ago/)
})
