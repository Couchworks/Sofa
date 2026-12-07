import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { kinds, linkTextOf } from './words'

type InboxItem = components['schemas']['InboxItemSummary']

test('an Inbox item outside a Work Item links to the issue, the Runners, the pull request, or the thing itself', () => {
  expect(linkTextOf({ kind: 'RequestAwaitingDelegation', url: 'https://github.com/acme/demo/issues/7' } as InboxItem)).toBe('The issue on GitHub')
  expect(linkTextOf({ kind: 'SubscriptionSignInEnding', url: '/runners' } as InboxItem)).toBe('Your Runners')
  expect(linkTextOf({ kind: 'PublishRefused', url: 'https://github.com/acme/demo/pull/41' } as InboxItem)).toBe('The pull request on GitHub')
  expect(linkTextOf({ kind: 'Other', url: '/somewhere' } as InboxItem)).toBe('Open it')
})

test('a Runner’s budget warning is named for the threshold it reached and links to its budget on Runners', () => {
  expect([kinds.RunnerBudgetNearlySpent, kinds.RunnerBudgetSpent]).toEqual(['Budget nearly spent', 'Budget spent'])
  expect(linkTextOf({ kind: 'RunnerBudgetSpent', url: '/runners' } as InboxItem)).toBe('Its budget on Runners')
})
