import { Link } from '@tanstack/react-router'
import { ChevronLeft } from 'lucide-react'
import type { components } from '@/api/schema'
import { momentOf } from '@/lib/moments'
import { OutsideAWorkItem } from './OutsideAWorkItem'
import { ProposalWait } from './ProposalWait'
import { kinds } from './words'
import { WorkItemWait } from './WorkItemWait'

type InboxItem = components['schemas']['InboxItemSummary']

export function InboxItemView({ workspaceId, item, project }: { workspaceId: string; item: InboxItem; project?: string }) {
  return (
    <section aria-label={item.title} className="mx-auto flex w-full max-w-3xl flex-col gap-4">
      <Link to="/inbox" search={{ project }} className="text-muted-foreground flex items-center gap-1 text-sm md:hidden">
        <ChevronLeft aria-hidden className="size-4" /> The Inbox
      </Link>
      <div className="flex flex-col gap-1">
        <p className="text-muted-foreground text-xs">
          {kinds[item.kind] ?? item.kind} · since {momentOf(item.raisedAt)}
        </p>
        <h2 className="font-heading text-lg font-medium">
          {item.workItemKey ? (
            <Link to="/work-items/$workItemKey" params={{ workItemKey: item.workItemKey }} className="underline-offset-4 hover:underline">
              {item.title}
            </Link>
          ) : (
            item.title
          )}
        </h2>
      </div>
      {item.kind === 'Proposal' ? (
        <ProposalWait workspaceId={workspaceId} item={item} />
      ) : item.workItemKey && item.kind !== 'PublishRefused' ? (
        <WorkItemWait workspaceId={workspaceId} item={item} workItemKey={item.workItemKey} />
      ) : (
        <OutsideAWorkItem item={item} />
      )}
    </section>
  )
}
