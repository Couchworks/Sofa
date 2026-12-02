import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useLeavingAsIs, useOneMoreRound } from './queries'

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function OneMoreRoundOrLeaveAsIs({ workspaceId, projectKey, workItem, wait }: Props) {
  const path = { workspaceId, key: projectKey, workItemKey: workItem.key }
  const oneMoreRound = useOneMoreRound()
  const leavingAsIs = useLeavingAsIs()
  const failure = oneMoreRound.error ?? leavingAsIs.error
  const deciding = oneMoreRound.isPending || leavingAsIs.isPending

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">{wait.why}</p>
      <p className="text-muted-foreground text-xs">
        One more round sends the fixes still open back to Implement, and the whole Review runs again. Leave as is files each of them as a follow-up, a new
        issue, and {workItem.key} waits for its pull request.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button disabled={deciding} onClick={() => oneMoreRound.mutate({ params: { path } })}>
          One more round
        </Button>
        <Button variant="outline" disabled={deciding} onClick={() => leavingAsIs.mutate({ params: { path } })}>
          Leave as is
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
