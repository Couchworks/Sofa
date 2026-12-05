import type { components } from '@/api/schema'
import { useProject } from '@/projects/queries'
import { hasGonePast, phasesShownFor } from './phases'
import { BlocksCard } from './BlocksCard'
import { StackCard } from './StackCard'
import { FollowUpsCard } from './FollowUpsCard'
import { PartCard } from './PartCard'
import { PhaseSection } from './PhaseSection'

type WorkItem = components['schemas']['WorkItemDetails']

export function WorkItemOverview({
  workspaceId,
  projectKey,
  item,
  nameOf,
}: {
  workspaceId: string
  projectKey: string
  item: WorkItem
  nameOf: (userId: string | null | undefined) => string
}) {
  const project = useProject(workspaceId, projectKey)
  return (
    <div className="flex flex-col gap-6">
      {item.root && item.part && <PartCard root={item.root.key} part={item.part} />}
      {item.blocks && <BlocksCard workspaceId={workspaceId} projectKey={projectKey} workItem={item} />}
      <StackCard workItem={item} />
      <FollowUpsCard workItem={item} />
      <section aria-label="Phases" className="flex flex-col gap-6">
        {phasesShownFor(item, project.data?.phases ?? []).map((phase, position, phases) => (
          <PhaseSection
            key={phase.name}
            workspaceId={workspaceId}
            projectKey={projectKey}
            workItem={item}
            phase={phase}
            wentPast={hasGonePast(item, phases, position)}
            nameOf={nameOf}
          />
        ))}
      </section>
    </div>
  )
}
