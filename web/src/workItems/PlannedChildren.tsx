import type { components } from '@/api/schema'
import { Markdown } from './Markdown'
import { onceDone } from './children'
import { wasApproved } from './phases'

type PhaseEnd = components['schemas']['PhaseEndDetails']

type PlannedChild = components['schemas']['PlannedChild']

export function PlannedChildren({ workItemKey, end, items }: { workItemKey: string; end: PhaseEnd; items: PlannedChild[] }) {
  return (
    <div className="flex flex-col gap-2">
      <p className="text-muted-foreground">
        {wasApproved(end)
          ? `${workItemKey} was split into these ${items.length} child Work Items.`
          : `Approving it splits ${workItemKey} into these ${items.length} child Work Items.`}
      </p>
      <ol aria-label="Children of the plan" className="flex flex-col gap-2">
        {items.map((child, at) => (
          <li key={at} className="flex flex-col gap-1 border-l-2 pl-3">
            <span className="font-medium">
              {at + 1}. {child.title}
              {child.blockedBy && child.blockedBy.length > 0 && (
                <span className="text-muted-foreground font-normal">, {onceDone(child.blockedBy.map(String))}</span>
              )}
            </span>
            <Markdown>{child.covers}</Markdown>
            {child.acceptanceCriteria && child.acceptanceCriteria.length > 0 && (
              <ul className="text-muted-foreground list-disc pl-5">
                {child.acceptanceCriteria.map((criterion) => (
                  <li key={criterion}>{criterion}</li>
                ))}
              </ul>
            )}
          </li>
        ))}
      </ol>
    </div>
  )
}
