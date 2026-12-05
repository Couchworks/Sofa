import { expect, test } from 'vitest'
import { findingOf, standingOfAFollowUp } from './followUps'

const followUp = { key: 'DEMO-5', title: 'Rename the helper', followsUpKey: 'DEMO-1', finding: 2 }

test('a follow-up stands as its state in its Phase, or merged once done', () => {
  expect(standingOfAFollowUp({ ...followUp, state: 'Blocked', phase: 'Plan' })).toBe('Blocked by the work it waits on in Plan')
  expect(standingOfAFollowUp({ ...followUp, state: 'Done', phase: 'Validate' })).toBe('Merged')
})

test('a follow-up names the Finding it follows up by its number and Work Item', () => {
  expect(findingOf('DEMO-1', 2)).toBe('Finding 2 of DEMO-1')
})
