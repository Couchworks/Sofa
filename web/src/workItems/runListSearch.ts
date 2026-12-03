import type { components } from '@/api/schema'

type RunState = components['schemas']['RunState']

export const runStateChoices = {
  underWay: { label: 'Waiting or running', states: ['Waiting', 'Running'] as RunState[] },
  ended: { label: 'Ended', states: ['Finished', 'Failed', 'Lost', 'Stopped', 'Refused'] as RunState[] },
  goneWrong: { label: 'Gone wrong', states: ['Failed', 'Lost', 'Stopped', 'Refused'] as RunState[] },
  all: { label: 'Every state', states: [] as RunState[] },
}

type RunStateChoice = keyof typeof runStateChoices

export type RunListSearch = { state?: RunStateChoice; project?: string; runner?: string }

const text = (value: unknown) => (typeof value === 'string' && value.length > 0 ? value : undefined)

export function runListSearchOf(search: Record<string, unknown>): RunListSearch {
  const state = Object.keys(runStateChoices).includes(search.state as string) ? (search.state as RunStateChoice) : undefined
  return { state, project: text(search.project), runner: text(search.runner) }
}

export function runStatesOf(search: RunListSearch) {
  return runStateChoices[search.state ?? 'all'].states
}

export function runsMatching<Run extends { projectKey?: string | null; runnerName?: string | null }>(runs: Run[], search: RunListSearch) {
  return runs.filter((run) => (!search.project || run.projectKey === search.project) && (!search.runner || run.runnerName === search.runner))
}
