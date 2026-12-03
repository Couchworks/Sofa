import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/badge'
import { useWorkItemsOfTheWorkspace } from '@/workItems/queries'
import { isWaitingOnAUser, workItemStates } from '@/workItems/words'

const latelyOf = (item: { openedAt: string; doneAt?: string | null }) => Date.parse(item.doneAt ?? item.openedAt)

export function HomeLately({ workspaceId }: { workspaceId: string }) {
  const workItems = useWorkItemsOfTheWorkspace(workspaceId, { state: [], phase: [], project: [] })
  const lately = [...(workItems.data ?? [])].sort((a, b) => latelyOf(b) - latelyOf(a)).slice(0, 6)
  return (
    <section aria-label="Lately" className="flex min-w-0 flex-col gap-3">
      <h2 className="font-heading flex items-baseline justify-between text-base font-medium">
        Lately
        <Link to="/work-items" className="text-muted-foreground text-sm font-normal underline-offset-4 hover:underline">
          Work Items
        </Link>
      </h2>
      {lately.length > 0 && (
        <ul className="divide-y overflow-hidden rounded-lg border">
          {lately.map((item) => (
            <li key={item.key}>
              <Link to="/work-items/$workItemKey" params={{ workItemKey: item.key }} className="hover:bg-muted/40 flex items-center gap-3 px-4 py-3 text-sm">
                <span className="w-20 shrink-0 font-mono whitespace-nowrap">{item.key}</span>
                <span className="min-w-0 truncate">{item.title}</span>
                <Badge className="ml-auto shrink-0" variant={item.state === 'Done' ? 'secondary' : isWaitingOnAUser(item.state) ? 'destructive' : 'outline'}>
                  {workItemStates[item.state]}
                </Badge>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
