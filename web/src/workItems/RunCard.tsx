import { useState } from 'react'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { momentOf } from '@/lib/moments'
import { RunDetailsView } from './RunDetailsView'

type WorkItemRun = components['schemas']['WorkItemRunDetails']

export function RunCard({ workspaceId, run }: { workspaceId: string; run: WorkItemRun }) {
  const [open, setOpen] = useState(false)

  return (
    <details
      aria-label={run.agentName ? `${run.phase} Run of the ${run.agentName}` : `${run.phase} Run of ${momentOf(run.startedAt)}`}
      className="rounded-lg border px-3 py-2"
      onToggle={(event) => setOpen(event.currentTarget.open)}
    >
      <summary className="flex cursor-pointer flex-wrap items-center gap-2 text-sm">
        {run.agentName && <span className="font-medium">{run.agentName}</span>}
        <span>Run of {momentOf(run.startedAt)}</span>
        {run.retryOf && <Badge variant="outline">a retry</Badge>}
        {run.goneOnWithout && <Badge variant="outline">gone on without</Badge>}
        <Badge variant={run.endedAs ? 'secondary' : 'default'}>{run.endedAs ?? 'Under way'}</Badge>
      </summary>
      {open && <RunDetailsView workspaceId={workspaceId} runId={run.runId} />}
    </details>
  )
}
