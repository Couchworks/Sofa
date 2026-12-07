import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { PreviewOfTheWorkItem } from './PreviewOfTheWorkItem'
import { TrackMenu } from './TrackMenu'
import { ValidationModeMenu } from './ValidationModeMenu'
import { WorkItemSpent } from './WorkItemSpent'
import { isWaitingOnAUser, workItemStates } from './words'

type WorkItem = components['schemas']['WorkItemDetails']

export function WorkItemHeader({
  workspaceId,
  projectKey,
  item,
  nameOf,
}: {
  workspaceId: string
  projectKey: string
  item: WorkItem
  nameOf: (userId: string | null | undefined) => string
}) {
  return (
    <div className="-mt-4 flex flex-col gap-2">
      <p className="text-lg">{item.title}</p>
      <div className="text-muted-foreground flex flex-wrap items-center gap-x-3 gap-y-1 text-sm">
        <Badge variant={item.state === 'Done' ? 'secondary' : isWaitingOnAUser(item.state) ? 'destructive' : 'default'}>{workItemStates[item.state]}</Badge>
        {item.phase && <span>in {item.phase}</span>}
        <TrackMenu key={item.track ?? 'not picked'} workspaceId={workspaceId} projectKey={projectKey} workItem={item} />
        <ValidationModeMenu workspaceId={workspaceId} projectKey={projectKey} workItem={item} />
        <a className="underline-offset-4 hover:underline" href={item.request.url}>
          {item.request.repository}#{String(item.request.number)}
        </a>
        {item.root && item.part && (
          <Link className="underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: item.root.key }}>
            child {String(item.part.place)} of {item.root.key}
          </Link>
        )}
        <span>{item.delegatingUserId ? `delegated by ${nameOf(item.delegatingUserId)}` : 'no one delegated it yet'}</span>
        <WorkItemSpent workspaceId={workspaceId} projectKey={projectKey} workItemKey={item.key} hasChildren={(item.children?.length ?? 0) > 0} />
        {item.preview && <PreviewOfTheWorkItem workItemKey={item.key} preview={item.preview} />}
      </div>
    </div>
  )
}
