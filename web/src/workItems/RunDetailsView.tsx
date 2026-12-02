import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { Contribution } from './Contribution'
import { Markdown } from './Markdown'
import { useRun } from './queries'
import { TranscriptView } from './TranscriptView'
import { isUnderWay } from './runs'
import { RunFacts } from './RunFacts'

export function RunDetailsView({ workspaceId, runId }: { workspaceId: string; runId: string }) {
  const run = useRun(workspaceId, runId)

  if (run.isPending) return <Badge variant="secondary">Loading the Run…</Badge>
  if (run.isError) return <p className="text-destructive text-sm">{problemOf(run.error, 'Sofa couldn’t find the Run.')}</p>

  const running = isUnderWay(run.data)
  return (
    <div className="mt-3 flex flex-col gap-4">
      <RunFacts workspaceId={workspaceId} run={run.data} />
      <details>
        <summary className="cursor-pointer text-sm font-medium">Brief</summary>
        <div className="mt-2">
          <Markdown>{run.data.brief ?? '_No Brief kept._'}</Markdown>
        </div>
      </details>
      {run.data.state === 'Finished' && run.data.outcome && <Contribution workspaceId={workspaceId} runId={runId} />}
      {run.data.question && (
        <div className="flex flex-col gap-1">
          <span className="text-muted-foreground text-sm">Asked:</span>
          <Markdown>{run.data.question.text}</Markdown>
        </div>
      )}
      <details open={running}>
        <summary className="cursor-pointer text-sm font-medium">Transcript</summary>
        <div className="mt-2">
          <TranscriptView workspaceId={workspaceId} runId={runId} running={running} />
        </div>
      </details>
    </div>
  )
}
