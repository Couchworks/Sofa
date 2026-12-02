import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { kinds } from './words'
import { momentOf } from '@/lib/moments'
import { workItemPath } from '@/lib/paths'
import { WorkItemWait } from './WorkItemWait'
import { OutsideAWorkItem } from './OutsideAWorkItem'

type InboxItem = components['schemas']['InboxItemSummary']

export function InboxCard({ workspaceId, item }: { workspaceId: string; item: InboxItem }) {
  return (
    <Card aria-label={item.title}>
      <CardHeader>
        <CardTitle className="flex flex-wrap items-center gap-2">
          <Badge variant="outline">{kinds[item.kind] ?? item.kind}</Badge>
          {item.workItemKey ? (
            <a className="underline-offset-4 hover:underline" href={workItemPath(item.projectKey, item.workItemKey)}>
              {item.title}
            </a>
          ) : (
            item.title
          )}
        </CardTitle>
        <CardDescription>Since {momentOf(item.raisedAt)}</CardDescription>
      </CardHeader>
      <CardContent>
        {item.workItemKey ? (
          <WorkItemWait workspaceId={workspaceId} item={item} workItemKey={item.workItemKey} />
        ) : (
          <OutsideAWorkItem item={item} />
        )}
      </CardContent>
    </Card>
  )
}
