import type { components } from '@/api/schema'

type Run = components['schemas']['RunDetails']
type RunState = components['schemas']['RunState']

const statesARetryFollows: RunState[] = ['Failed', 'Lost', 'Refused', 'Stopped']

export function mayBeRetried(run: Run) {
  return statesARetryFollows.includes(run.state) && !run.retriedBy
}

export function isUnderWay(run: Run) {
  return run.state === 'Waiting' || run.state === 'Running'
}
