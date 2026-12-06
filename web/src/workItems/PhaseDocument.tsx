import type { components } from '@/api/schema'
import { Contribution } from './Contribution'
import { PlannedChildren } from './PlannedChildren'
import { lastEndOf } from './sections'

type WorkItem = components['schemas']['WorkItemDetails']

export function PhaseDocument({ workspaceId, item, phase }: { workspaceId: string; item: WorkItem; phase: 'Spec' | 'Plan' }) {
  const end = lastEndOf(item, phase)
  if (!end) return null
  const itsGateListsItsProposals = phase === 'Plan' && item.waiting?.kind === 'Approval' && item.waiting.waitId === end.runId
  return (
    <section aria-label={`The ${phase.toLowerCase()}`} className="flex flex-col gap-6">
      <Contribution workspaceId={workspaceId} runId={end.runId} withProposals={!itsGateListsItsProposals} />
      {end.children && end.children.length > 1 && <PlannedChildren workItemKey={item.key} end={end} items={end.children} />}
    </section>
  )
}
