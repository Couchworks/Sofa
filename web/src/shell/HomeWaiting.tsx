import { Link } from '@tanstack/react-router'
import { EmptyState } from '@/components/EmptyState'
import { Badge } from '@/components/ui/badge'
import { inOrder } from '@/inbox/grouping'
import { useInbox } from '@/inbox/queries'
import { kinds } from '@/inbox/words'
import { sinceOf } from '@/lib/moments'

export function HomeWaiting({ workspaceId }: { workspaceId: string }) {
  const inbox = useInbox(workspaceId)
  const first = inOrder(inbox.data ?? []).slice(0, 5)
  return (
    <section aria-label="Waiting for you" className="flex min-w-0 flex-col gap-3">
      <h2 className="font-heading flex items-baseline justify-between text-base font-medium">
        Waiting for you
        <Link to="/inbox" className="text-muted-foreground text-sm font-normal underline-offset-4 hover:underline">
          The Inbox
        </Link>
      </h2>
      {inbox.data?.length === 0 && <EmptyState title="Nothing waits for you.">Questions, Gates and anything gone wrong show here.</EmptyState>}
      {first.length > 0 && (
        <ul className="divide-y overflow-hidden rounded-lg border">
          {first.map((item) => (
            <li key={item.id}>
              <Link to="/inbox/$itemId" params={{ itemId: item.id }} className="hover:bg-muted/40 flex items-center gap-3 px-4 py-3 text-sm">
                <Badge variant="outline">{kinds[item.kind] ?? item.kind}</Badge>
                <span className="min-w-0 truncate">{item.title}</span>
                <span className="text-muted-foreground ml-auto shrink-0 text-xs">{sinceOf(item.raisedAt)}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
