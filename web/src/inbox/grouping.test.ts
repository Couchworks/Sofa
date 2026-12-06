import { expect, test } from 'vitest'
import { groupsOf, nextOpenAfter } from './grouping'

const item = (id: string, kind: string, projectKey = 'WEB') => ({
  id,
  kind,
  for: 'TheUser',
  subjectId: id,
  projectKey,
  workItemKey: `${projectKey}-1`,
  title: id,
  detail: '',
  url: '',
  raisedAt: '2026-11-28T09:00:00Z',
})

test('the Inbox is grouped by kind, Questions first, keeping its order within each kind', () => {
  const groups = groupsOf([item('a', 'RunGoneWrong'), item('b', 'Approval'), item('c', 'Question'), item('d', 'Approval')] as never)

  expect(groups.map(({ label, items }) => [label, items.map(({ id }) => id)])).toEqual([
    ['Question', ['c']],
    ['Gate to approve', ['b', 'd']],
    ['Run gone wrong', ['a']],
  ])
})

test('proposals come after what holds up a Work Item', () => {
  const groups = groupsOf([item('a', 'Proposal'), item('b', 'Validation'), item('c', 'SubscriptionSignedOut')] as never)

  expect(groups.map(({ label }) => label)).toEqual(['Validate', 'Proposal', 'Signed out'])
})

test('a Project chosen keeps only its items', () => {
  expect(groupsOf([item('a', 'Approval', 'WEB'), item('b', 'Approval', 'DOTNET')] as never, 'DOTNET').flatMap(({ items }) => items.map(({ id }) => id))).toEqual(['b'])
})

test('an item acted on and gone opens the one after it, or else the one before, or none', () => {
  expect(nextOpenAfter(['a', 'b', 'c'], ['a', 'c'], 'b')).toBe('c')
  expect(nextOpenAfter(['a', 'b', 'c'], ['a', 'b'], 'c')).toBe('b')
  expect(nextOpenAfter(['a'], [], 'a')).toBeUndefined()
  expect(nextOpenAfter(['a', 'b'], ['a', 'b'], 'b')).toBe('b')
  expect(nextOpenAfter([], ['a'], 'z')).toBe('z')
})
