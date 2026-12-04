import type { components } from '@/api/schema'
import { together } from '@/lib/words'
import { patternSteps } from './words'

type WorkItem = components['schemas']['WorkItemDetails']
type Phase = components['schemas']['PhaseDetails']
type PhaseEnd = components['schemas']['PhaseEndDetails']
type PhaseEndStanding = components['schemas']['PhaseEndStanding']
type WorkItemRun = components['schemas']['WorkItemRunDetails']
type PatternStep = components['schemas']['PatternStep']

const phasesAChildNeverEnters = new Set(['Triage', 'Spec', 'Plan', 'Showcase'])

export function phasesShownFor(workItem: WorkItem, phases: Phase[]) {
  return phases.filter((phase) => !workItem.root || !phasesAChildNeverEnters.has(phase.name))
}

export function hasGonePast(workItem: WorkItem, phases: Phase[], position: number) {
  return workItem.state === 'Done' || phases.slice(position + 1).some((later) => later.name === workItem.phase)
}

export function progressIn(workItem: WorkItem, phase: Phase, wentPast: boolean) {
  const runs = workItem.runs.filter((run) => run.phase === phase.name)
  const ends = workItem.phaseEnds.filter((end) => end.phase === phase.name)
  const skippedOnTheSmallTrack = workItem.track === 'Small' && phase.name === 'Spec' && runs.length === 0
  return {
    runs,
    ends,
    skippedOnTheSmallTrack,
    skipped: skippedOnTheSmallTrack || (wentPast && runs.length === 0),
    current: workItem.phase === phase.name && workItem.state !== 'Done',
  }
}

function stepOf(run: WorkItemRun) {
  return run.step ?? 'Solo'
}

export function ranOnlySoloRuns(runs: WorkItemRun[]) {
  return runs.every((run) => stepOf(run) === 'Solo' && !Number(run.round))
}

export function stepsOf(runs: WorkItemRun[]) {
  const steps: { step: PatternStep; round: number; runsOfTheStep: WorkItemRun[] }[] = []
  for (const run of runs) {
    const last = steps.at(-1)
    if (last && last.step === stepOf(run) && last.round === Number(run.round)) last.runsOfTheStep.push(run)
    else steps.push({ step: stepOf(run), round: Number(run.round), runsOfTheStep: [run] })
  }
  return steps
}

export function headingOfStep(step: PatternStep, round: number) {
  if (step === 'Solo') return round > 0 ? `Fix round ${round}` : 'Built'
  return `${round > 0 ? `Round ${round} · ` : ''}${patternSteps[step]}`
}

export function nameOfStep(step: PatternStep, round: number) {
  if (step === 'Comment') return `Comments of round ${round}`
  if (step === 'Revision') return `Revision of round ${round}`
  if (step === 'Solo') return round > 0 ? `Fix round ${round}` : 'Built'
  if (round > 0) return `${step} of round ${round}`
  return step
}

export function stillObjecting(workItem: WorkItem, end: PhaseEnd) {
  const round = workItem.runs.find((run) => run.runId === end.runId)?.round
  const names = workItem.runs
    .filter((run) => run.phase === end.phase && run.step === 'Comment' && run.round === round && run.endedAs === 'Finished: objects')
    .map((run) => `the ${run.agentName ?? 'Planner'}`)
  return together(names) || 'no one'
}

export function isTheLatestOfItsPhase(workItem: WorkItem, end: PhaseEnd) {
  return workItem.phaseEnds.filter((other) => other.phase === end.phase).at(-1)?.runId === end.runId
}

const standingsAfterApproval: PhaseEndStanding[] = ['Approved', 'WentOn', 'Unverified', 'Verified']

export function wasApproved(end: PhaseEnd) {
  return standingsAfterApproval.includes(end.standing)
}
