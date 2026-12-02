import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useGoingOnWithout, useRetrying } from './queries'

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function RetryTheRun({ workspaceId, projectKey, workItem, wait }: Props) {
  const retrying = useRetrying()
  const goingOnWithout = useGoingOnWithout()
  const failure = retrying.error ?? goingOnWithout.error
  const deciding = retrying.isPending || goingOnWithout.isPending

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      {wait.mayGoOnWithoutIt && (
        <p className="text-muted-foreground text-xs">
          It is one Run of a Panel: retry it, or go on without it, and the Lead synthesises the plans that finished without it.
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button disabled={deciding} onClick={() => retrying.mutate({ params: { path: { workspaceId, runId: wait.waitId } } })}>
          Retry
        </Button>
        {wait.mayGoOnWithoutIt && (
          <Button
            variant="outline"
            disabled={deciding}
            onClick={() =>
              goingOnWithout.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, runId: wait.waitId } } })
            }
          >
            Go on without it
          </Button>
        )}
      </div>
      {failure && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(failure, 'Sofa couldn’t do that.')}
        </p>
      )}
    </div>
  )
}
