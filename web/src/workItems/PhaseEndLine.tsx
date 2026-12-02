import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { useApproving } from './queries'
import { momentOf } from '@/lib/moments'
import { isTheLatestOfItsPhase, stillObjecting } from './phases'
import { standings } from './words'
import { PlannedChildren } from './PlannedChildren'

type WorkItem = components['schemas']['WorkItemDetails']

type PhaseEnd = components['schemas']['PhaseEndDetails']

export function PhaseEndLine({
  workspaceId,
  projectKey,
  workItem,
  end,
  nameOf,
}: {
  workspaceId: string
  projectKey: string
  workItem: WorkItem
  end: PhaseEnd
  nameOf: (userId: string | null | undefined) => string
}) {
  const lookingAt = useApproving()

  return (
    <div className="flex flex-col gap-1 text-sm">
      <p>
        Ended <span className="font-mono">{end.outcome}</span> on {momentOf(end.endedAt)}:{' '}
        <Badge variant={end.standing === 'Unverified' ? 'destructive' : 'outline'}>{standings[end.standing]}</Badge>
        {end.decidedAt && (
          <span className="text-muted-foreground">
            {' '}
            by {nameOf(end.decidedByUserId)} on {momentOf(end.decidedAt)}
          </span>
        )}
      </p>
      {end.ranOutOfRounds && (
        <p className="text-destructive">Its Discussion ran out of rounds; still objecting: {stillObjecting(workItem, end)}.</p>
      )}
      {end.comment && <p className="text-muted-foreground border-l-2 pl-3 whitespace-pre-wrap">{end.comment}</p>}
      {end.children && end.children.length > 1 && <PlannedChildren workItemKey={workItem.key} end={end} items={end.children} />}
      {end.standing === 'Unverified' && isTheLatestOfItsPhase(workItem, end) && (
        <div>
          <Button
            variant="outline"
            disabled={lookingAt.isPending}
            onClick={() => lookingAt.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key, phase: end.phase } } })}
          >
            Mark the {end.phase} as looked at
          </Button>
        </div>
      )}
    </div>
  )
}
