import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useResolving } from './queries'

type Props = { workspaceId: string; projectKey: string; workItem: WorkItem; wait: Wait }

type WorkItem = components['schemas']['WorkItemDetails']

type Wait = components['schemas']['WaitDetails']

export function ResolveTheConflict({ workspaceId, projectKey, workItem, wait }: Props) {
  const resolving = useResolving()
  const pullRequest = workItem.pullRequest

  return (
    <div className="flex flex-col gap-2">
      <p className="text-sm">
        {wait.why}
        {pullRequest && (
          <>
            {' '}
            <a className="underline underline-offset-4" href={pullRequest.url}>
              {pullRequest.repository}#{String(pullRequest.number)}
            </a>
          </>
        )}
      </p>
      <p className="text-muted-foreground text-xs">
        Resolve starts a Run of Implement that merges the main branch into its branch, resolves the conflict and pushes. Or resolve it on GitHub yourself, and {workItem.key} waits for its pull request again.
      </p>
      <div>
        <Button
          disabled={resolving.isPending}
          onClick={() => resolving.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } } })}
        >
          Resolve
        </Button>
      </div>
      {resolving.isError && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(resolving.error, 'The conflict couldn’t be sent to resolve.')}
        </p>
      )}
    </div>
  )
}
