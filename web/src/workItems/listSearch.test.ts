import { expect, test } from 'vitest'
import { filtersOf, listSearchOf, searchSortedBy, sortingOf, stateChoices, tallyOf } from './listSearch'

test('an address with no filters lists every Work Item not done yet, newest first', () => {
  const search = listSearchOf({})

  expect(filtersOf(search)).toEqual({ state: stateChoices.open.states, phase: [], project: [], delegatingUser: undefined })
  expect(stateChoices.open.states).not.toContain('Done')
  expect(sortingOf(search)).toEqual([{ id: 'openedAt', desc: true }])
})

test("an address's filters are read back, and anything else in it is dropped", () => {
  expect(listSearchOf({ state: 'done', phase: 'Plan', project: 'WEB', delegatedBy: 'u1', sort: 'key', ascending: 'true', other: 'x' })).toEqual({
    state: 'done',
    phase: 'Plan',
    project: 'WEB',
    delegatedBy: 'u1',
    sort: 'key',
    ascending: true,
  })
  expect(listSearchOf({ state: 'sideways', phase: 'Dance', sort: 'colour', project: '' })).toEqual({
    state: undefined,
    phase: undefined,
    project: undefined,
    delegatedBy: undefined,
    sort: undefined,
    ascending: undefined,
  })
})

test('every state is the one filter that asks for no state', () => {
  expect(filtersOf(listSearchOf({ state: 'all' })).state).toEqual([])
})

test('sorting is kept in the address, the default sort leaving it out', () => {
  expect(searchSortedBy({ project: 'WEB' }, [{ id: 'state', desc: false }])).toEqual({ project: 'WEB', sort: 'state', ascending: true })
  expect(searchSortedBy({ sort: 'state' }, [{ id: 'openedAt', desc: true }])).toEqual({ sort: undefined, ascending: undefined })
})

test('a Project’s Work Items are tallied as waiting for a User, under way or done, each once', () => {
  const listed = (projectKey: string, state: string) => ({ projectKey, state }) as Parameters<typeof tallyOf>[0][number]
  const workItems = [
    listed('WEB', 'AwaitsApproval'),
    listed('WEB', 'AwaitsDelegation'),
    listed('WEB', 'Running'),
    listed('WEB', 'Blocked'),
    listed('WEB', 'QueuedToMerge'),
    listed('WEB', 'Done'),
    listed('DOTNET', 'Running'),
  ]

  expect(tallyOf(workItems, 'WEB')).toEqual({ waiting: 2, underWay: 3, done: 1 })
  expect(tallyOf(workItems, 'NONE')).toEqual({ waiting: 0, underWay: 0, done: 0 })
})

test('under way is every state not done that isn’t waiting for a User', () => {
  expect([...stateChoices.waiting.states, ...stateChoices.underWay.states].sort()).toEqual([...stateChoices.open.states].sort())
})
