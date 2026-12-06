import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { linkTextOf } from './words'

type InboxItem = components['schemas']['InboxItemSummary']

test('an Inbox item outside a Work Item links to the issue, the Runners, the pull request, or the thing itself', () => {
  expect(linkTextOf({ kind: 'RequestAwaitingDelegation', url: 'https://github.com/acme/demo/issues/7' } as InboxItem)).toBe('The issue on GitHub')
  expect(linkTextOf({ kind: 'SubscriptionSignInEnding', url: '/runners' } as InboxItem)).toBe('Your Runners')
  expect(linkTextOf({ kind: 'PublishRefused', url: 'https://github.com/acme/demo/pull/41' } as InboxItem)).toBe('The pull request on GitHub')
  expect(linkTextOf({ kind: 'Other', url: '/somewhere' } as InboxItem)).toBe('Open it')
})
