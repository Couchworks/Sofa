import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useRetrying, useStopping } from './queries'
import { isUnderWay, mayBeRetried } from './runs'

type Run = components['schemas']['RunDetails']

export function RunActions({ workspaceId, run }: { workspaceId: string; run: Run }) {
  const retrying = useRetrying()
  const stopping = useStopping()
  const retriable = mayBeRetried(run)
  const stoppable = isUnderWay(run)
  const failure = retrying.error ?? stopping.error

  if (!retriable && !stoppable) return null
  return (
    <div className="flex flex-wrap items-center gap-2">
      {retriable && (
        <Button
          variant="outline"
          disabled={retrying.isPending}
          onClick={() => retrying.mutate({ params: { path: { workspaceId, runId: run.id } } })}
        >
          Retry
        </Button>
      )}
      {stoppable && (
        <Button
          variant="outline"
          disabled={stopping.isPending}
          onClick={() => stopping.mutate({ params: { path: { workspaceId, runId: run.id } } })}
        >
          Stop
        </Button>
      )}
      {failure && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(failure, 'Sofa couldn’t do that.')}
        </p>
      )}
    </div>
  )
}
