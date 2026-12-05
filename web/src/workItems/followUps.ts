import type { components } from '@/api/schema'
import { workItemStates } from './words'

type RequestFollowUp = components['schemas']['RequestFollowUp']

export function standingOfAFollowUp(followUp: RequestFollowUp) {
  if (followUp.state === 'Done') return 'Merged'
  return `${workItemStates[followUp.state]}${followUp.phase ? ` in ${followUp.phase}` : ''}`
}

export function findingOf(key: string, finding: number | string) {
  return `Finding ${String(finding)} of ${key}`
}
