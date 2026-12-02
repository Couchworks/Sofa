import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { WaitActions } from '@/workItems/WaitActions'
import { useWorkItem } from '@/workItems/queries'

type InboxItem = components['schemas']['InboxItemSummary']

export function WorkItemWait({ workspaceId, item, workItemKey }: { workspaceId: string; item: InboxItem; workItemKey: string }) {
  const workItem = useWorkItem(workspaceId, item.projectKey, workItemKey)

  if (workItem.isPending) return <Badge variant="secondary">Loading {workItemKey}…</Badge>
  if (workItem.isError) return <p className="text-sm">{item.detail}</p>
  if (workItem.data.waiting?.waitId !== item.subjectId) {
    return <p className="text-muted-foreground text-sm">{item.detail} It no longer waits for this.</p>
  }

  return <WaitActions workspaceId={workspaceId} projectKey={item.projectKey} workItem={workItem.data} wait={workItem.data.waiting} />
}
