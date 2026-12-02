import { expect, test } from 'vitest'
import { phasePath, projectPath, routeOf, workItemPath } from './paths'

const at = (pathname: string, search = '') => routeOf({ pathname, search })

test('a Project, its Phases and its Work Items have paths of their own, encoded', () => {
  expect(projectPath('DEMO')).toBe('/projects/DEMO')
  expect(phasePath('DEMO', 'Spec')).toBe('/projects/DEMO/phases/Spec')
  expect(workItemPath('DEMO', 'DEMO-1')).toBe('/projects/DEMO/work-items/DEMO-1')
  expect(workItemPath('A B', 'A B-1')).toBe('/projects/A%20B/work-items/A%20B-1')
})

test('each path built is read back as the page it names', () => {
  expect(at(projectPath('A B'))).toEqual({ page: 'project', projectKey: 'A B' })
  expect(at(phasePath('DEMO', 'Implement'))).toEqual({ page: 'phase', projectKey: 'DEMO', phase: 'Implement' })
  expect(at(workItemPath('DEMO', 'DEMO-4'))).toEqual({ page: 'workItem', projectKey: 'DEMO', workItemKey: 'DEMO-4' })
})

test('the fixed pages are read by their path, and any other path is Home', () => {
  expect(at('/inbox')).toEqual({ page: 'inbox' })
  expect(at('/projects')).toEqual({ page: 'projects' })
  expect(at('/runners')).toEqual({ page: 'runners' })
  expect(at('/team')).toEqual({ page: 'team' })
  expect(at('/setup')).toEqual({ page: 'setup' })
  expect(at('/signed-in')).toEqual({ page: 'signedIn' })
  expect(at('/')).toEqual({ page: 'home' })
  expect(at('/nowhere')).toEqual({ page: 'home' })
})

test('signing in reads where to return to and why the last try failed', () => {
  expect(at('/sign-in', '?returnUrl=%2Fconnect%2Fauthorize%3Fx%3D1&problem=Wrong+password')).toEqual({
    page: 'signIn',
    returnUrl: '/connect/authorize?x=1',
    problem: 'Wrong password',
  })
  expect(at('/sign-in')).toEqual({ page: 'signIn', returnUrl: null, problem: null })
})
