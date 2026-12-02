import { Badge } from '@/components/ui/badge'
import { useRunners } from './queries'
import { RunnerItem } from './RunnerItem'

export function RunnerList({ workspaceId }: { workspaceId: string }) {
  const runners = useRunners(workspaceId)

  if (runners.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (runners.isError) return <Badge variant="destructive">Unreachable</Badge>
  if (runners.data.length === 0) {
    return <p className="text-muted-foreground text-sm">No Runners yet: add one below to start Runs on.</p>
  }

  return (
    <ul className="flex flex-col gap-3">
      {runners.data.map((runner) => (
        <li key={runner.id}>
          <RunnerItem workspaceId={workspaceId} runner={runner} />
        </li>
      ))}
    </ul>
  )
}
