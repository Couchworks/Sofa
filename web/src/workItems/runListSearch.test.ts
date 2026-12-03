import { expect, test } from 'vitest'
import { runListSearchOf, runsMatching, runStatesOf } from './runListSearch'

test('the Runs list shows every state unless one is chosen in the address', () => {
  expect(runStatesOf(runListSearchOf({}))).toEqual([])
  expect(runStatesOf(runListSearchOf({ state: 'underWay' }))).toEqual(['Waiting', 'Running'])
  expect(runListSearchOf({ state: 'sideways', project: '', runner: 'Ada' })).toEqual({ state: undefined, project: undefined, runner: 'Ada' })
})

test("a Project and a Runner chosen keep only that Project's Runs on that Runner", () => {
  const runs = [
    { id: 1, projectKey: 'WEB', runnerName: 'Ada' },
    { id: 2, projectKey: 'DOTNET', runnerName: 'Ada' },
    { id: 3, projectKey: 'WEB', runnerName: null },
  ]

  expect(runsMatching(runs, { project: 'WEB' }).map(({ id }) => id)).toEqual([1, 3])
  expect(runsMatching(runs, { project: 'WEB', runner: 'Ada' }).map(({ id }) => id)).toEqual([1])
})
