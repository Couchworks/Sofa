import { Link } from '@tanstack/react-router'
import { EmptyState } from '@/components/EmptyState'
import { Badge } from '@/components/ui/badge'
import { sinceOf } from '@/lib/moments'
import { useRuns } from '@/workItems/queries'
import { runStates } from '@/workItems/words'

export function HomeRunning({ workspaceId }: { workspaceId: string }) {
  const runs = useRuns(workspaceId, ['Running', 'Waiting'])
  return (
    <section aria-label="Running now" className="flex min-w-0 flex-col gap-3">
      <h2 className="font-heading flex items-baseline justify-between text-base font-medium">
        Running now
        <Link to="/runs" search={{ state: 'underWay' }} className="text-muted-foreground text-sm font-normal underline-offset-4 hover:underline">
          Runs
        </Link>
      </h2>
      {runs.data?.length === 0 && <EmptyState title="No Run is under way.">Runs show here while they wait for a Runner or run.</EmptyState>}
      {runs.data && runs.data.length > 0 && (
        <ul className="divide-y overflow-hidden rounded-lg border">
          {runs.data.slice(0, 5).map(({ run, agentName, workItemKey }) => (
            <li key={run.id}>
              <Link to="/runs/$runId" params={{ runId: run.id }} className="hover:bg-muted/40 flex items-center gap-3 px-4 py-3 text-sm">
                <Badge variant={run.state === 'Running' ? 'default' : 'outline'}>{runStates[run.state]}</Badge>
                <span className="min-w-0 truncate">
                  {agentName ?? 'A Run'} in {run.phase}
                  {workItemKey && <span className="text-muted-foreground"> · {workItemKey}</span>}
                </span>
                <span className="text-muted-foreground ml-auto shrink-0 text-xs">{sinceOf(run.startedAt ?? run.queuedAt)}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
