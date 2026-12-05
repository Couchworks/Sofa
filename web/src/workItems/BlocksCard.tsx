import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { problemOf } from '@/lib/problems'
import { AddABlock } from './AddABlock'
import { BlockList } from './BlockList'
import { mayStillBeBlocked } from './blocks'
import { useRemovingABlock } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']
type RequestBlock = components['schemas']['RequestBlock']

export function BlocksCard({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const removing = useRemovingABlock()
  const blocks = workItem.blocks ?? { blockedBy: [], blocking: [] }
  const done = workItem.state === 'Done'
  const addable = mayStillBeBlocked(workItem)
  const remove = (block: RequestBlock) =>
    removing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, blockingKey: block.key } } })

  if (blocks.blockedBy.length === 0 && blocks.blocking.length === 0) {
    return !addable ? null : (
      <details className="rounded-lg border p-3 text-sm">
        <summary className="cursor-pointer">No Request blocks it or waits on it</summary>
        <div className="mt-3">
          <AddABlock workspaceId={workspaceId} projectKey={projectKey} workItem={workItem} />
        </div>
      </details>
    )
  }

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>Blocks</CardTitle>
        <CardDescription>
          A blocked Request starts from the Integration branches of the Requests blocking it, once each is in Validate or merged, and never merges before them.
        </CardDescription>
      </CardHeader>
      <CardContent className="mt-3 flex flex-col gap-4">
        {blocks.blockedBy.length > 0 && (
          <BlockList
            label="Blocked by"
            blocks={blocks.blockedBy}
            correction="It corrects this"
            onRemove={done ? undefined : remove}
            removing={removing.isPending}
          />
        )}
        {blocks.blocking.length > 0 && <BlockList label="Blocking" blocks={blocks.blocking} correction="Its Correction" />}
        {removing.error && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(removing.error, 'Sofa couldn’t remove the Block.')}
          </p>
        )}
        {addable && <AddABlock workspaceId={workspaceId} projectKey={projectKey} workItem={workItem} />}
      </CardContent>
    </Card>
  )
}
