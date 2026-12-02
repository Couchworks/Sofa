import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { addableTo, mayAddTo, mayRemoveFrom, panelRoleOf, swappableFor } from './panels'

type Agent = components['schemas']['AgentDetails']

const agents = [
  { id: 'lead', role: 'Lead' },
  { id: 'p1', role: 'Planner' },
  { id: 'p2', role: 'Planner' },
  { id: 'p3', role: 'Planner' },
  { id: 'r1', role: 'Reviewer' },
] as Agent[]
const ids = (chosen: Agent[]) => chosen.map((agent) => agent.id)

test('a Panel is of Planners or Reviewers, by its pattern', () => {
  expect(panelRoleOf.Solo).toBeNull()
  expect(panelRoleOf.Panel).toBe('Planner')
  expect(panelRoleOf.ReviewAndTriage).toBe('Reviewer')
})

test('an Agent of the Panel’s role not on it yet may be added, or swapped in for one on it', () => {
  expect(ids(addableTo(['p1', 'p2'], agents, 'Planner'))).toEqual(['p3'])
  expect(ids(swappableFor('p1', ['p1', 'p2'], agents, 'Planner'))).toEqual(['p1', 'p3'])
})

test('a Panel keeps two to five Agents', () => {
  expect(mayRemoveFrom(['p1', 'p2'])).toBe(false)
  expect(mayRemoveFrom(['p1', 'p2', 'p3'])).toBe(true)
  expect(mayAddTo(['p1', 'p2', 'p3', 'p4'])).toBe(true)
  expect(mayAddTo(['p1', 'p2', 'p3', 'p4', 'p5'])).toBe(false)
})
