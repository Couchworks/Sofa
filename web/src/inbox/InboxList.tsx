import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { useInbox } from './queries'
import { InboxCard } from './InboxCard'

export function InboxList({ workspaceId }: { workspaceId: string }) {
  const inbox = useInbox(workspaceId)

  if (inbox.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (inbox.isError) {
    return (
      <p role="alert" className="text-destructive text-sm">
        {problemOf(inbox.error, 'Sofa could not read your Inbox.')}
      </p>
    )
  }
  if (inbox.data.length === 0) {
    return <p className="text-muted-foreground text-sm">Nothing waits for you. Sofa puts Questions, Gates and anything gone wrong here.</p>
  }

  return (
    <ul aria-label="Inbox" className="flex flex-col gap-4">
      {inbox.data.map((item) => (
        <li key={item.id}>
          <InboxCard workspaceId={workspaceId} item={item} />
        </li>
      ))}
    </ul>
  )
}
