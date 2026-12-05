import type { components } from '@/api/schema'

type WorkItem = components['schemas']['WorkItemDetails']

export function mayStillBeBlocked(workItem: WorkItem) {
  return (
    workItem.state !== 'Done' &&
    workItem.state !== 'AwaitsIntegrationBranch' &&
    !workItem.integrationBranch &&
    !workItem.runs.some((run) => run.phase === 'Implement')
  )
}
