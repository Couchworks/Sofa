import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { changesOf, phaseChangeOf, roundsOf } from './phases'

type Phase = components['schemas']['PhaseDetails']

const solo = {
  name: 'Implement',
  pattern: 'Solo',
  castAgentId: 'builder',
  panel: [],
  discussionRounds: null,
  fixRounds: '2',
  gate: 'Auto',
  sandbox: 'OwnBranch',
  instructions: 'Build it.',
} as unknown as Phase

test('a round limit is a number, or none when the Phase has no such rounds', () => {
  expect(roundsOf(null)).toBeNull()
  expect(roundsOf('3')).toBe(3)
  expect(roundsOf(0)).toBe(0)
})

test('a Phase’s changes start from how it is', () => {
  expect(changesOf(solo)).toEqual({
    castAgentId: 'builder',
    panel: [],
    discussionRounds: null,
    fixRounds: 2,
    gate: 'Auto',
    sandbox: 'OwnBranch',
    instructions: 'Build it.',
  })
})

test('a change sends a Panel only for a pattern with one, and only the round limits the Phase has', () => {
  expect(phaseChangeOf(solo, { ...changesOf(solo), panel: ['p1', 'p2'], fixRounds: 3 })).toEqual({
    castAgentId: 'builder',
    gate: 'Auto',
    sandbox: 'OwnBranch',
    instructions: 'Build it.',
    panel: undefined,
    discussionRounds: undefined,
    fixRounds: 3,
  })
  const panel = { ...solo, pattern: 'Panel', panel: ['p1', 'p2'], discussionRounds: 1, fixRounds: null } as Phase
  expect(phaseChangeOf(panel, changesOf(panel))).toMatchObject({ panel: ['p1', 'p2'], discussionRounds: 1, fixRounds: undefined })
})
