import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import {
  hasGonePast,
  headingOfStep,
  isTheLatestOfItsPhase,
  nameOfStep,
  phasesShownFor,
  progressIn,
  ranOnlySoloRuns,
  stepsOf,
  stillObjecting,
  wasApproved,
} from './phases'

type WorkItem = components['schemas']['WorkItemDetails']
type Phase = components['schemas']['PhaseDetails']
type PhaseEnd = components['schemas']['PhaseEndDetails']
type WorkItemRun = components['schemas']['WorkItemRunDetails']

const phase = (name: string) => ({ name }) as Phase
const flow = ['Triage', 'Spec', 'Plan', 'Implement', 'Review'].map(phase)
const run = (fields: Partial<WorkItemRun>) => ({ runId: 'r', phase: 'Plan', step: 'Solo', round: 0, endedAs: null, ...fields }) as WorkItemRun
const end = (fields: Partial<PhaseEnd>) => ({ runId: 'r', phase: 'Plan', standing: 'WentOn', ...fields }) as PhaseEnd
const workItem = (fields: Partial<WorkItem>) => ({ state: 'Running', phase: 'Plan', track: 'Full', root: null, runs: [], phaseEnds: [], ...fields }) as WorkItem

test('a child shows only the Phases after its root’s plan', () => {
  expect(phasesShownFor(workItem({}), flow).map((shown) => shown.name)).toEqual(['Triage', 'Spec', 'Plan', 'Implement', 'Review'])
  expect(phasesShownFor(workItem({ root: { key: 'DEMO-1' } as WorkItem['root'] }), flow).map((shown) => shown.name)).toEqual([
    'Implement',
    'Review',
  ])
})

test('a Phase has been gone past once a later one is reached, or the Work Item is done', () => {
  expect(hasGonePast(workItem({ phase: 'Plan' }), flow, 1)).toBe(true)
  expect(hasGonePast(workItem({ phase: 'Plan' }), flow, 2)).toBe(false)
  expect(hasGonePast(workItem({ phase: 'Plan', state: 'Done' }), flow, 4)).toBe(true)
})

test('a Phase with no Run is skipped once gone past, and Spec on the Small Track says why', () => {
  const small = workItem({ track: 'Small', phase: 'Plan', runs: [run({ phase: 'Plan' })] })

  expect(progressIn(small, phase('Spec'), true)).toMatchObject({ skipped: true, skippedOnTheSmallTrack: true, current: false })
  expect(progressIn(small, phase('Triage'), true)).toMatchObject({ skipped: true, skippedOnTheSmallTrack: false })
  expect(progressIn(small, phase('Plan'), false)).toMatchObject({ skipped: false, current: true })
  expect(progressIn(workItem({ state: 'Done', phase: 'Plan' }), phase('Plan'), true).current).toBe(false)
})

test('a Phase’s Runs and ends are its own', () => {
  const item = workItem({
    runs: [run({ runId: 'spec', phase: 'Spec' }), run({ runId: 'plan', phase: 'Plan' })],
    phaseEnds: [end({ runId: 'spec', phase: 'Spec' })],
  })

  const { runs, ends } = progressIn(item, phase('Spec'), true)

  expect(runs.map((ran) => ran.runId)).toEqual(['spec'])
  expect(ends.map((ended) => ended.runId)).toEqual(['spec'])
})

test('Runs are grouped into the steps of their pattern, round by round, in the order they ran', () => {
  const runs = [
    run({ runId: 'a', step: 'Panel' }),
    run({ runId: 'b', step: 'Panel' }),
    run({ runId: 'c', step: 'Synthesis' }),
    run({ runId: 'd', step: 'Comment', round: 1 }),
    run({ runId: 'e', step: 'Comment', round: '1' }),
    run({ runId: 'f', step: 'Revision', round: 1 }),
  ]

  expect(stepsOf(runs).map(({ step, round, runsOfTheStep }) => [step, round, runsOfTheStep.map((ran) => ran.runId)])).toEqual([
    ['Panel', 0, ['a', 'b']],
    ['Synthesis', 0, ['c']],
    ['Comment', 1, ['d', 'e']],
    ['Revision', 1, ['f']],
  ])
})

test('Runs of a Solo pattern with no fix round are shown without steps', () => {
  expect(ranOnlySoloRuns([run({}), run({})])).toBe(true)
  expect(ranOnlySoloRuns([run({}), run({ round: 1 })])).toBe(false)
  expect(ranOnlySoloRuns([run({ step: 'Panel' })])).toBe(false)
})

test('a Run with no step is a Solo Run, as its contract’s default says', () => {
  const unstepped = run({ step: undefined })

  expect(ranOnlySoloRuns([unstepped])).toBe(true)
  expect(stepsOf([unstepped, run({ round: 1 })]).map(({ step, round }) => [step, round])).toEqual([
    ['Solo', 0],
    ['Solo', 1],
  ])
})

test('each step has a heading and a name', () => {
  expect(headingOfStep('Solo', 0)).toBe('Built')
  expect(headingOfStep('Solo', 2)).toBe('Fix round 2')
  expect(headingOfStep('Panel', 0)).toBe('Panel: each Agent on its own, at once')
  expect(headingOfStep('Comment', 1)).toBe('Round 1 · Discussion: each Planner comments on the plan, agreeing or objecting')
  expect(nameOfStep('Comment', 1)).toBe('Comments of round 1')
  expect(nameOfStep('Revision', 2)).toBe('Revision of round 2')
  expect(nameOfStep('Solo', 0)).toBe('Built')
  expect(nameOfStep('Solo', 1)).toBe('Fix round 1')
  expect(nameOfStep('Synthesis', 0)).toBe('Synthesis')
  expect(nameOfStep('Panel', 3)).toBe('Panel of round 3')
})

test('a Discussion run out of rounds names the Planners still objecting in its last round', () => {
  const item = workItem({
    runs: [
      run({ runId: 'old', step: 'Comment', round: 1, agentName: 'Robust Planner', endedAs: 'Finished: objects' }),
      run({ runId: 'a', step: 'Comment', round: 2, agentName: 'Robust Planner', endedAs: 'Finished: objects' }),
      run({ runId: 'b', step: 'Comment', round: 2, agentName: 'Simplest Planner', endedAs: 'Finished: agrees' }),
      run({ runId: 'c', step: 'Comment', round: 2, agentName: null, endedAs: 'Finished: objects' }),
      run({ runId: 'revision', step: 'Revision', round: 2 }),
    ],
  })

  expect(stillObjecting(item, end({ runId: 'revision' }))).toBe('the Robust Planner and the Planner')
  expect(stillObjecting(workItem({ runs: [run({ runId: 'revision', step: 'Revision', round: 1 })] }), end({ runId: 'revision' }))).toBe('no one')
})

test('only the latest end of a Phase may be marked as looked at', () => {
  const item = workItem({ phaseEnds: [end({ runId: 'first' }), end({ runId: 'spec', phase: 'Spec' }), end({ runId: 'second' })] })

  expect(isTheLatestOfItsPhase(item, end({ runId: 'second' }))).toBe(true)
  expect(isTheLatestOfItsPhase(item, end({ runId: 'first' }))).toBe(false)
})

test('a plan’s children were made once its end was approved or went on', () => {
  expect(wasApproved(end({ standing: 'Approved' }))).toBe(true)
  expect(wasApproved(end({ standing: 'WentOn' }))).toBe(true)
  expect(wasApproved(end({ standing: 'Unverified' }))).toBe(true)
  expect(wasApproved(end({ standing: 'Verified' }))).toBe(true)
  expect(wasApproved(end({ standing: 'AwaitsApproval' }))).toBe(false)
  expect(wasApproved(end({ standing: 'SentBack' }))).toBe(false)
})
