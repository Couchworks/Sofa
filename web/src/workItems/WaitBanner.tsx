import type { components } from '@/api/schema'
import { momentOf } from '@/lib/moments'
import { WaitActions } from './WaitActions'

type WorkItem = components['schemas']['WorkItemDetails']

export function WaitBanner({ workspaceId, projectKey, item }: { workspaceId: string; projectKey: string; item: WorkItem }) {
  if (!item.waiting) return null
  return (
    <section aria-label="What it waits for" className="border-destructive/40 bg-destructive/5 flex flex-col gap-3 rounded-lg border p-4">
      <div className="text-sm">
        <p className="font-medium">Waiting for a User since {momentOf(item.waiting.since)}</p>
        {item.waiting.kind === 'Approval' && <p>{item.waiting.why}</p>}
      </div>
      <WaitActions workspaceId={workspaceId} projectKey={projectKey} workItem={item} wait={item.waiting} showsTheDocument={false} />
    </section>
  )
}
