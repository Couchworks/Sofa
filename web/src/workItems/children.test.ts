import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { onceDone, waitOf } from './children'

type ChildOfAWorkItem = components['schemas']['ChildOfAWorkItem']

const child = (fields: Partial<ChildOfAWorkItem>) => ({ state: 'Running', waiting: null, blockedBy: [], ...fields }) as ChildOfAWorkItem

test('a child waits for what its wait says, for the children blocking it, or as its state says', () => {
  expect(waitOf(child({ state: 'AwaitsAnswer', waiting: { why: 'Its Implement Run asked a Question.' } as ChildOfAWorkItem['waiting'] }))).toBe(
    'Its Implement Run asked a Question.',
  )
  expect(waitOf(child({ state: 'Blocked', blockedBy: ['DEMO-2', 'DEMO-3'] }))).toBe('Blocked by DEMO-2 and DEMO-3')
  expect(waitOf(child({ state: 'Running' }))).toBe('Running')
})

test('a blocked child starts once the children blocking it are done', () => {
  expect(onceDone(['DEMO-2'])).toBe('once DEMO-2 is done')
  expect(onceDone(['1', '2'])).toBe('once 1 and 2 are done')
})
