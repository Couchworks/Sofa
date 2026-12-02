import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { isUnderWay, mayBeRetried } from './runs'

type Run = components['schemas']['RunDetails']
type RunState = components['schemas']['RunState']

const run = (state: RunState, retriedBy: string | null = null) => ({ state, retriedBy }) as Run

test('a Run that failed, was lost, refused or stopped may be retried once', () => {
  for (const state of ['Failed', 'Lost', 'Refused', 'Stopped'] as const) {
    expect(mayBeRetried(run(state))).toBe(true)
    expect(mayBeRetried(run(state, 'run-2'))).toBe(false)
  }
  for (const state of ['Waiting', 'Running', 'Finished'] as const) {
    expect(mayBeRetried(run(state))).toBe(false)
  }
})

test('a Run waiting for a Runner or running is under way', () => {
  expect(isUnderWay(run('Waiting'))).toBe(true)
  expect(isUnderWay(run('Running'))).toBe(true)
  expect(isUnderWay(run('Finished'))).toBe(false)
  expect(isUnderWay(run('Stopped'))).toBe(false)
})
