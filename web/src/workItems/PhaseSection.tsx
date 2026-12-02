import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { RunCard } from './RunCard'
import { gates } from '@/projects/words'
import { headingOfStep, nameOfStep, progressIn, ranOnlySoloRuns, stepsOf } from './phases'
import { PhaseEndLine } from './PhaseEndLine'

type WorkItem = components['schemas']['WorkItemDetails']

type Phase = components['schemas']['PhaseDetails']

export function PhaseSection({
  workspaceId,
  projectKey,
  workItem,
  phase,
  wentPast,
  nameOf,
}: {
  workspaceId: string
  projectKey: string
  workItem: WorkItem
  phase: Phase
  wentPast: boolean
  nameOf: (userId: string | null | undefined) => string
}) {
  const { runs, ends, skippedOnTheSmallTrack, skipped, current } = progressIn(workItem, phase, wentPast)

  return (
    <section aria-label={`${phase.name} Phase`} className="flex flex-col gap-2">
      <h2 className="flex flex-wrap items-center gap-2 font-medium">
        {phase.name}
        {current && <Badge>now</Badge>}
        {skipped && <Badge variant="outline">{skippedOnTheSmallTrack ? 'skipped on the Small Track' : 'skipped'}</Badge>}
        <span className="text-muted-foreground text-xs font-normal">Gate: {gates[phase.gate]}</span>
      </h2>
      {ends.map((end) => (
        <PhaseEndLine key={end.runId} workspaceId={workspaceId} projectKey={projectKey} workItem={workItem} end={end} nameOf={nameOf} />
      ))}
      {runs.length === 0 && !skipped && (
        <p className="text-muted-foreground text-sm">
          {phase.name === 'Integrate' ? 'No Run: the Integrator runs only when a pull request no longer merges.' : 'No Run yet.'}
        </p>
      )}
      {ranOnlySoloRuns(runs)
        ? runs.map((run) => <RunCard key={run.runId} workspaceId={workspaceId} run={run} />)
        : stepsOf(runs).map(({ step, round, runsOfTheStep }, position) => (
            <div key={`${step}-${position}`} className="flex flex-col gap-2">
              <h3 className="text-muted-foreground text-xs font-medium">
                {headingOfStep(step, round)}
              </h3>
              <ul aria-label={nameOfStep(step, round)} className="flex flex-col gap-2">
                {runsOfTheStep.map((run) => (
                  <li key={run.runId}>
                    <RunCard workspaceId={workspaceId} run={run} />
                  </li>
                ))}
              </ul>
            </div>
          ))}
    </section>
  )
}
