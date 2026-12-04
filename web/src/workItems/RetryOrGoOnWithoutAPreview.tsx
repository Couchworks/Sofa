import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useGoingOnWithoutAPreview, useRetryingThePreview } from './queries'

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function RetryOrGoOnWithoutAPreview({ workspaceId, projectKey, workItem, wait }: Props) {
  const retrying = useRetryingThePreview()
  const goingOn = useGoingOnWithoutAPreview()
  const failure = retrying.error ?? goingOn.error
  const deciding = retrying.isPending || goingOn.isPending
  const path = { params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } } }

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      <p className="text-muted-foreground text-xs">
        Retry waits for the Preview of the head again, such as once its deployment is run again. Going on without a Preview has the Showcaser show the
        change from its code alone, its guide saying no Preview was seen.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button disabled={deciding} onClick={() => retrying.mutate(path)}>
          Retry
        </Button>
        <Button variant="outline" disabled={deciding} onClick={() => goingOn.mutate(path)}>
          Go on without a Preview
        </Button>
      </div>
      {failure && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(failure, 'Sofa couldn’t do that.')}
        </p>
      )}
    </div>
  )
}
