import type { components } from '@/api/schema'
import { runStates } from './words'
import { RunActions } from './RunActions'

type Run = components['schemas']['RunDetails']

export function RunFacts({ workspaceId, run }: { workspaceId: string; run: Run }) {
  return (
    <div className="flex flex-col gap-2 text-sm">
      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1">
        <dt className="text-muted-foreground">State</dt>
        <dd>{runStates[run.state]}</dd>
        {run.why && (
          <>
            <dt className="text-muted-foreground">Why</dt>
            <dd>{run.why}</dd>
          </>
        )}
        <dt className="text-muted-foreground">Model</dt>
        <dd>{run.model}</dd>
        <dt className="text-muted-foreground">Attempt</dt>
        <dd>{String(run.attempt)}</dd>
      </dl>
      <RunActions workspaceId={workspaceId} run={run} />
    </div>
  )
}
