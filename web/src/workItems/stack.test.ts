import { expect, test } from 'vitest'
import { standingInTheStack } from './stack'

const request = {
  key: 'DEMO-4',
  title: 'Add a theme switch',
  state: 'AwaitsValidation',
  phase: 'Validate',
  accepted: false,
  acceptedWith: null,
} as const

test('a Request of a Stack stands merged, accepted with another, accepted, or where it is in its Flow', () => {
  expect(standingInTheStack({ ...request, state: 'Done', accepted: true })).toBe('Merged, Accepted')
  expect(standingInTheStack({ ...request, state: 'Done' })).toBe('Merged')
  expect(
    standingInTheStack({
      ...request,
      state: 'AwaitsTheStack',
      accepted: true,
      acceptedWith: 'DEMO-7',
    }),
  ).toBe('Accepted with DEMO-7')
  expect(standingInTheStack({ ...request, state: 'QueuedToMerge', accepted: true })).toBe('Accepted')
  expect(standingInTheStack(request)).toBe('Waiting for Validation in Validate')
})
