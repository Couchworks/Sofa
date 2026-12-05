import type { components } from '@/api/schema'
import { workItemStates } from './words'

type WorkItem = components['schemas']['WorkItemDetails']
type StackedRequest = components['schemas']['StackedRequest']

export function unacceptedBelow(workItem: WorkItem) {
  return (workItem.stack?.below ?? []).filter((request) => request.state !== 'Done' && !request.accepted)
}

export function standingInTheStack(request: StackedRequest) {
  if (request.state === 'Done') return request.accepted ? 'Merged, Accepted' : 'Merged'
  if (request.acceptedWith) return `Accepted with ${request.acceptedWith}`
  if (request.accepted) return 'Accepted'
  return `${workItemStates[request.state]}${request.phase ? ` in ${request.phase}` : ''}`
}
