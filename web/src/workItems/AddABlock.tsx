import { useState } from 'react'
import type { components } from '@/api/schema'
import { Dropdown } from '@/components/Dropdown'
import { Label } from '@/components/ui/label'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { useAddingABlock, useWorkItemsOfTheWorkspace } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

export function AddABlock({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const [chosen, setChosen] = useState('')
  const adding = useAddingABlock()
  const workItems = useWorkItemsOfTheWorkspace(workspaceId, { project: [projectKey] })
  const related = new Set([workItem.key, ...(workItem.blocks?.blockedBy ?? []).map((block) => block.key)])
  const requests = (workItems.data ?? [])
    .filter((request) => !request.rootKey && !request.followsUpKey && !related.has(request.key))
    .map((request) => ({ value: request.key, label: `${request.key} · ${request.title}` }))
  const pickerId = `block-of-${workItem.key}`

  if (requests.length === 0) return null

  return (
    <div className="flex flex-col gap-2">
      <Label htmlFor={pickerId}>Add a Request blocking it</Label>
      <div className="flex flex-wrap gap-2">
        <Dropdown id={pickerId} className="max-w-sm" options={requests} value={chosen} onValueChange={setChosen} />
        <Button
          variant="outline"
          disabled={!chosen || adding.isPending}
          onClick={() =>
            adding.mutate(
              { params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { blockedBy: chosen } },
              { onSuccess: () => setChosen('') },
            )
          }
        >
          Add the Block
        </Button>
      </div>
      {adding.error && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(adding.error, 'Sofa couldn’t add the Block.')}
        </p>
      )}
    </div>
  )
}
