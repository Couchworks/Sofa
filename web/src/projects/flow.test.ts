import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { castOf, limitsOf, settingsOf } from './flow'

type Phase = components['schemas']['PhaseDetails']
type Agent = components['schemas']['AgentDetails']

const agents = [
  { id: 'lead', name: 'Lead' },
  { id: 'simplest', name: 'Simplest Planner' },
  { id: 'robust', name: 'Robust Planner' },
] as Agent[]
const phase = (fields: Partial<Phase>) =>
  ({ pattern: 'Solo', castAgentId: 'lead', panel: [], gate: 'Auto', sandbox: 'ReadOnly', discussionRounds: null, fixRounds: null, ...fields }) as Phase

test('a Phase’s cast is its Agent, with its Panel when it has one', () => {
  expect(castOf(phase({}), agents)).toBe('Lead')
  expect(castOf(phase({ pattern: 'Panel', panel: ['simplest', 'robust'] }), agents)).toBe('Lead, with Simplest Planner and Robust Planner')
  expect(castOf(phase({ pattern: 'Panel', panel: ['simplest', 'gone'] }), agents)).toBe(
    'Lead, with Simplest Planner and an Agent no longer in the Project',
  )
  expect(castOf(phase({ castAgentId: 'gone' }), agents)).toBe('an Agent no longer in the Project')
})

test('a Phase’s limits name its Discussion and fix rounds, when it has them', () => {
  expect(limitsOf(phase({}))).toEqual([])
  expect(limitsOf(phase({ discussionRounds: 0, fixRounds: '1' }))).toEqual(['no Discussion rounds', '1 fix round'])
  expect(limitsOf(phase({ discussionRounds: 2 }))).toEqual(['2 Discussion rounds'])
})

test('a Phase’s settings are its pattern, Gate, Sandbox and limits', () => {
  expect(settingsOf(phase({ pattern: 'ReviewAndTriage', gate: 'ReviewAfterwards', sandbox: 'ReadOnlyOnItsBranch', fixRounds: 2 }))).toBe(
    'Panel, then Review-and-triage · Review afterwards Gate · Read-only, on the Work Item’s branch · 2 fix rounds',
  )
})
