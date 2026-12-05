import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { RunRow } from './RunRow'
import { gates } from '@/projects/words'
import { headingOfStep, nameOfStep, progressIn, ranOnlySoloRuns, stepsOf } from './phases'
import { PhaseEndLine } from './PhaseEndLine'

const noRunYet: Partial<Record<Phase['name'], string>> = {
  Integrate: 'No Run: the Integrator runs only when a pull request no longer merges.',
  Showcase: 'No Run yet: the Showcaser starts once the Preview of the Integration branch’s head is ready.',
  Validate: 'No Runs: a User validates the work here, and Sofa merges it as its Validation mode says.',
}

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
          {noRunYet[phase.name] ?? 'No Run yet.'}
        </p>
      )}
      {ranOnlySoloRuns(runs)
        ? runs.map((run) => <RunRow key={run.runId} run={run} />)
        : stepsOf(runs).map(({ step, round, runsOfTheStep }, position) => (
            <div key={`${step}-${position}`} className="flex flex-col gap-2">
              <h3 className="text-muted-foreground text-xs font-medium">
                {headingOfStep(step, round)}
              </h3>
              <ul aria-label={nameOfStep(step, round)} className="flex flex-col gap-2">
                {runsOfTheStep.map((run) => (
                  <li key={run.runId}>
                    <RunRow run={run} />
                  </li>
                ))}
              </ul>
            </div>
          ))}
      {phase.name === 'Showcase' && workItem.guide && (
        <Link
          to="/work-items/$workItemKey/$tab"
          params={{ workItemKey: workItem.key, tab: 'validation' }}
          className="self-start text-sm underline underline-offset-4"
        >
          See the Validation guide
        </Link>
      )}
    </section>
  )
}
