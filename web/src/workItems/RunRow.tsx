import { Link } from '@tanstack/react-router'
import { ChevronRight } from 'lucide-react'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { momentOf } from '@/lib/moments'

type WorkItemRun = components['schemas']['WorkItemRunDetails']

export function RunRow({ run }: { run: WorkItemRun }) {
  return (
    <Link
      to="/runs/$runId"
      params={{ runId: run.runId }}
      className="hover:bg-muted/50 flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2 text-sm"
    >
      {run.agentName && <span className="font-medium">{run.agentName}</span>}
      <span className="text-muted-foreground">Run of {momentOf(run.startedAt)}</span>
      {run.retryOf && <Badge variant="outline">a retry</Badge>}
      {run.goneOnWithout && <Badge variant="outline">gone on without</Badge>}
      <Badge variant={run.endedAs ? 'secondary' : 'default'} className="ml-auto">
        {run.endedAs ?? 'Under way'}
      </Badge>
      <ChevronRight aria-hidden className="text-muted-foreground size-4" />
    </Link>
  )
}
