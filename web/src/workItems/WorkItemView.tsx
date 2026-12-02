import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useProject } from '@/projects/queries'
import { useUserNames } from '@/team/queries'
import { useWorkItem } from './queries'
import { WaitActions } from './WaitActions'
import { momentOf } from '@/lib/moments'
import { hasGonePast, phasesShownFor } from './phases'
import { isWaitingOnAUser, workItemStates } from './words'
import { projectPath, workItemPath } from '@/lib/paths'
import { TrackCard } from './TrackCard'
import { PhaseSection } from './PhaseSection'
import { PartCard } from './PartCard'
import { ChildrenCard } from './ChildrenCard'
import { FindingsCard } from './FindingsCard'
import { QuestionsCard } from './QuestionsCard'
import { PullRequestCard } from './PullRequestCard'

export function WorkItemView({ workspaceId, projectKey, workItemKey }: { workspaceId: string; projectKey: string; workItemKey: string }) {
  const workItem = useWorkItem(workspaceId, projectKey, workItemKey)
  const project = useProject(workspaceId, projectKey)
  const nameOf = useUserNames(workspaceId)

  if (workItem.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (workItem.isError) {
    return (
      <p role="alert" className="text-destructive text-sm">
        {problemOf(workItem.error, 'Sofa could not find that Work Item.')}
      </p>
    )
  }

  const item = workItem.data
  return (
    <>
      <div className="flex flex-col gap-2">
        <p className="text-lg">{item.title}</p>
        <div className="text-muted-foreground flex flex-wrap items-center gap-2 text-sm">
          <Badge variant={item.state === 'Done' ? 'secondary' : isWaitingOnAUser(item.state) ? 'destructive' : 'default'}>
            {workItemStates[item.state]}
          </Badge>
          {item.phase && <span>in {item.phase}</span>}
          <a className="underline-offset-4 hover:underline" href={item.request.url}>
            {item.request.repository}#{String(item.request.number)}
          </a>
          {item.root && item.part && (
            <a className="underline-offset-4 hover:underline" href={workItemPath(projectKey, item.root.key)}>
              child {String(item.part.place)} of {item.root.key}
            </a>
          )}
          <span>{item.delegatingUserId ? `delegated by ${nameOf(item.delegatingUserId)}` : 'no one delegated it yet'}</span>
          <a className="underline-offset-4 hover:underline" href={projectPath(projectKey)}>
            Project {projectKey}
          </a>
        </div>
      </div>
      {item.waiting && (
        <Card aria-label="What it waits for">
          <CardHeader>
            <CardTitle>Waiting for a User</CardTitle>
            <CardDescription>Since {momentOf(item.waiting.since)}</CardDescription>
          </CardHeader>
          <CardContent>
            <WaitActions workspaceId={workspaceId} projectKey={projectKey} workItem={item} wait={item.waiting} />
          </CardContent>
        </Card>
      )}
      {item.root && item.part && <PartCard root={item.root.key} part={item.part} />}
      {item.children && item.children.length > 0 && <ChildrenCard projectKey={projectKey} items={item.children} integrationBranch={item.integrationBranch} />}
      <TrackCard key={item.track ?? 'not picked'} workspaceId={workspaceId} projectKey={projectKey} workItem={item} />
      <Card>
        <CardHeader>
          <CardTitle>Phases</CardTitle>
          <CardDescription>Each Phase it went through, with how it ended and every Run in it.</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-4">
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
        </CardContent>
      </Card>
      <FindingsCard workItem={item} nameOf={nameOf} />
      <QuestionsCard workItem={item} nameOf={nameOf} />
      <PullRequestCard workItem={item} />
    </>
  )
}
