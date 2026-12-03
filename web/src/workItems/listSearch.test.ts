import { expect, test } from 'vitest'
import { filtersOf, listSearchOf, searchSortedBy, sortingOf, stateChoices } from './listSearch'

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
