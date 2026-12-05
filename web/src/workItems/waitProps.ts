import type { components } from '@/api/schema'

export type WaitProps = {
  workspaceId: string
  projectKey: string
  workItem: components['schemas']['WorkItemDetails']
  wait: components['schemas']['WaitDetails']
  theDocument?: 'inFull' | 'summarised' | 'linked'
}
