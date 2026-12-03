import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { sinceOf } from '@/lib/moments'

type InboxItem = components['schemas']['InboxItemSummary']

export function InboxRow({ item, open, project }: { item: InboxItem; open: boolean; project?: string }) {
  return (
    <Link
      to="/inbox/$itemId"
      params={{ itemId: item.id }}
      search={{ project }}
      aria-current={open ? 'true' : undefined}
      className={`flex flex-col gap-0.5 border-b px-4 py-3 text-sm ${open ? 'bg-muted/40 border-l-primary border-l-2' : 'hover:bg-muted/50'}`}
    >
      <span className="flex items-center gap-2 text-xs">
        <span className="font-mono">{item.workItemKey ?? item.projectKey}</span>
        <span className="text-muted-foreground ml-auto">{sinceOf(item.raisedAt)}</span>
      </span>
      <span className="line-clamp-2 font-medium">{item.workItemKey ? item.title.replace(`${item.workItemKey}: `, '') : item.title}</span>
      <span className="text-muted-foreground line-clamp-1 text-xs">{item.detail}</span>
    </Link>
  )
}
