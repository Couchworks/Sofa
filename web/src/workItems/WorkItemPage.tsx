import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { NativeSelect } from '@/components/NativeSelect'
import { Page } from '@/shell/Page'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { isAboutWorkItems } from '@/live/liveConnection'
import { Markdown } from './Markdown'
import { RunCard } from './RunCard'
import { WaitActions } from './WaitActions'
import { gates, isWaitingOnAUser, momentOf, patternSteps, standings, together, workItemStates } from './words'
import { projectPath, workItemPath } from '@/lib/paths'

type WorkItem = components['schemas']['WorkItemDetails']
type Phase = components['schemas']['PhaseDetails']
type PhaseEnd = components['schemas']['PhaseEndDetails']
type WorkItemRun = components['schemas']['WorkItemRunDetails']
type PatternStep = components['schemas']['PatternStep']
type Finding = components['schemas']['FindingDetails']
type Settlement = NonNullable<Finding['settledAs']>
type Track = NonNullable<components['schemas']['Track']>
type PlannedChild = components['schemas']['PlannedChild']
type ChildOfAWorkItem = components['schemas']['ChildOfAWorkItem']

const phasesOfAChild = new Set(['Triage', 'Spec', 'Plan'])

const tracks: Record<Track, string> = {
  Full: 'Full: every Phase',
  Small: 'Small: no Spec, its plan reviewed afterwards',
}

export function WorkItemPage({ projectKey, workItemKey }: { projectKey: string; workItemKey: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={workItemKey}>
      {workspace && <WorkItemView workspaceId={workspace.id} projectKey={projectKey} workItemKey={workItemKey} />}
    </Page>
  )
}

function useUserNames(workspaceId: string) {
  const names = api.useQuery('get', '/api/workspaces/{workspaceId}/user-names', { params: { path: { workspaceId } } })
  return (userId: string | null | undefined) =>
    (userId && names.data?.find((user) => user.userId === userId)?.name) ?? 'a User'
}

function WorkItemView({ workspaceId, projectKey, workItemKey }: { workspaceId: string; projectKey: string; workItemKey: string }) {
  const path = { workspaceId, key: projectKey, workItemKey }
  const workItem = api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}', { params: { path } })
  const project = api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}', { params: { path: { workspaceId, key: projectKey } } })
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
          {project.data?.phases.filter((phase) => !item.root || !phasesOfAChild.has(phase.name)).map((phase, position, phases) => (
            <PhaseSection
              key={phase.name}
              workspaceId={workspaceId}
              projectKey={projectKey}
              workItem={item}
              phase={phase}
              wentPast={item.state === 'Done' || phases.slice(position + 1).some((later) => later.name === item.phase)}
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

function TrackCard({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const [track, setTrack] = useState<Track | ''>(workItem.track ?? '')
  const queries = useQueryClient()
  const changing = api.useMutation('put', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/track', {
    onSuccess: () => void queries.invalidateQueries({ predicate: isAboutWorkItems }),
  })
  const done = workItem.state === 'Done'

  return (
    <Card size="sm">
      <form
        aria-label="Track"
        onSubmit={(event) => {
          event.preventDefault()
          if (track) {
            changing.mutate({ params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } }, body: { track } })
          }
        }}
      >
        <CardHeader>
          <CardTitle>Track</CardTitle>
          <CardDescription>
            {workItem.track
              ? `${workItem.track}, ${workItem.trackChosenByAUser ? 'chosen by a User' : 'picked by Triage'}.`
              : 'Triage picks it, unless you choose one first.'}{' '}
            {done ? 'It is done, so its Track no longer changes anything.' : 'A change applies to the Phases still ahead.'}
          </CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-wrap items-end gap-2">
          <div className="flex flex-col gap-1">
            <Label htmlFor="track">Track</Label>
            <NativeSelect id="track" value={track} disabled={done} onChange={(event) => setTrack(event.target.value as Track)}>
              {!workItem.track && <option value="">Not picked yet</option>}
              {Object.entries(tracks).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </NativeSelect>
          </div>
          <Button type="submit" variant="outline" disabled={done || !track || track === workItem.track || changing.isPending}>
            Change the Track
          </Button>
          {changing.isError && (
            <p role="alert" className="text-destructive w-full text-sm">
              {problemOf(changing.error, 'The Track couldn’t be changed.')}
            </p>
          )}
        </CardContent>
      </form>
    </Card>
  )
}

function PhaseSection({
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
  const runs = workItem.runs.filter((run) => run.phase === phase.name)
  const ends = workItem.phaseEnds.filter((end) => end.phase === phase.name)
  const skippedOnTheSmallTrack = workItem.track === 'Small' && phase.name === 'Spec' && runs.length === 0
  const skipped = skippedOnTheSmallTrack || (wentPast && runs.length === 0)
  const current = workItem.phase === phase.name && workItem.state !== 'Done'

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
      {runs.every((run) => run.step === 'Solo' && !Number(run.round))
        ? runs.map((run) => <RunCard key={run.runId} workspaceId={workspaceId} run={run} />)
        : stepsOf(runs).map(({ step, round, runsOfTheStep }, position) => (
            <div key={`${step}-${position}`} className="flex flex-col gap-2">
              <h3 className="text-muted-foreground text-xs font-medium">
                {step === 'Solo' ? (round > 0 ? `Fix round ${round}` : 'Built') : `${round > 0 ? `Round ${round} · ` : ''}${patternSteps[step]}`}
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

function stepsOf(runs: WorkItemRun[]) {
  const steps: { step: PatternStep; round: number; runsOfTheStep: WorkItemRun[] }[] = []
  for (const run of runs) {
    const last = steps.at(-1)
    if (last && last.step === run.step && last.round === Number(run.round)) last.runsOfTheStep.push(run)
    else steps.push({ step: run.step, round: Number(run.round), runsOfTheStep: [run] })
  }
  return steps
}

function nameOfStep(step: PatternStep, round: number) {
  if (step === 'Comment') return `Comments of round ${round}`
  if (step === 'Revision') return `Revision of round ${round}`
  if (step === 'Solo') return round > 0 ? `Fix round ${round}` : 'Built'
  if (round > 0) return `${step} of round ${round}`
  return step
}

function stillObjecting(workItem: WorkItem, end: PhaseEnd) {
  const round = workItem.runs.find((run) => run.runId === end.runId)?.round
  const names = workItem.runs
    .filter((run) => run.phase === end.phase && run.step === 'Comment' && run.round === round && run.endedAs === 'Finished: objects')
    .map((run) => `the ${run.agentName ?? 'Planner'}`)
  return names.length > 1 ? `${names.slice(0, -1).join(', ')} and ${names.at(-1)}` : (names[0] ?? 'no one')
}

function PhaseEndLine({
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
  const queries = useQueryClient()
  const lookingAt = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/phases/{phase}/approval', {
    onSuccess: () => void queries.invalidateQueries({ predicate: isAboutWorkItems }),
  })
  const isTheLatestOfItsPhase = workItem.phaseEnds.filter((e) => e.phase === end.phase).at(-1)?.runId === end.runId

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
      {end.standing === 'Unverified' && isTheLatestOfItsPhase && (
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

function PlannedChildren({ workItemKey, end, items }: { workItemKey: string; end: PhaseEnd; items: PlannedChild[] }) {
  const approved = end.standing === 'Approved' || end.standing === 'WentOn' || end.standing === 'Unverified' || end.standing === 'Verified'
  return (
    <div className="flex flex-col gap-2">
      <p className="text-muted-foreground">
        {approved
          ? `${workItemKey} was split into these ${items.length} child Work Items.`
          : `Approving it splits ${workItemKey} into these ${items.length} child Work Items.`}
      </p>
      <ol aria-label="Children of the plan" className="flex flex-col gap-2">
        {items.map((child, at) => (
          <li key={at} className="flex flex-col gap-1 border-l-2 pl-3">
            <span className="font-medium">
              {at + 1}. {child.title}
              {child.blockedBy && child.blockedBy.length > 0 && (
                <span className="text-muted-foreground font-normal">
                  , once {together(child.blockedBy.map(String))} {child.blockedBy.length === 1 ? 'is' : 'are'} done
                </span>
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

function PartCard({ root, part }: { root: string; part: NonNullable<WorkItem['part']> }) {
  return (
    <Card size="sm">
      <section aria-label={`Its part of ${root}`}>
        <CardHeader>
          <CardTitle>Its part of {root}</CardTitle>
          <CardDescription>What {root}’s approved plan leaves to this child; its spec and plan are {root}’s.</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-2 text-sm">
          <Markdown>{part.covers}</Markdown>
          {part.acceptanceCriteria.length > 0 && (
            <ul className="list-disc pl-5">
              {part.acceptanceCriteria.map((criterion) => (
                <li key={criterion}>{criterion}</li>
              ))}
            </ul>
          )}
          <p className="text-muted-foreground">
            {part.blockedBy.length === 0
              ? 'Nothing blocks it.'
              : `It starts once ${together(part.blockedBy)} ${part.blockedBy.length === 1 ? 'is' : 'are'} done.`}
          </p>
        </CardContent>
      </section>
    </Card>
  )
}

function waitOf(child: ChildOfAWorkItem) {
  if (child.waiting) return child.waiting.why
  if (child.state === 'Blocked') return `Blocked by ${together(child.blockedBy)}`
  return workItemStates[child.state]
}

function ChildrenCard({ projectKey, items, integrationBranch }: { projectKey: string; items: ChildOfAWorkItem[]; integrationBranch?: string | null }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Children</CardTitle>
        <CardDescription>
          The child Work Items its approved plan split it into, each built and reviewed on its own
          {integrationBranch ? (
            <>
              {' '}
              and merged by Sofa into its Integration branch, <code className="font-mono">{integrationBranch}</code>
            </>
          ) : null}
          .
        </CardDescription>
      </CardHeader>
      <CardContent>
        <table aria-label="Children" className="w-full text-left text-sm">
          <thead className="text-muted-foreground text-xs">
            <tr>
              <th className="py-1 font-medium">Key</th>
              <th className="py-1 font-medium">Title</th>
              <th className="py-1 font-medium">Phase</th>
              <th className="py-1 font-medium">What it waits for</th>
              <th className="py-1 font-medium">Pull request</th>
            </tr>
          </thead>
          <tbody className="divide-y">
            {items.map((child) => (
              <tr key={child.id}>
                <td className="py-2 pr-2 font-mono">
                  <a className="underline-offset-4 hover:underline" href={workItemPath(projectKey, child.key)}>
                    {child.key}
                  </a>
                </td>
                <td className="py-2 pr-2">{child.title}</td>
                <td className="py-2 pr-2">{child.phase ?? '—'}</td>
                <td className={`py-2 pr-2 ${isWaitingOnAUser(child.state) ? 'text-destructive' : ''}`}>{waitOf(child)}</td>
                <td className="py-2">
                  {child.pullRequest ? (
                    <a className="underline-offset-4 hover:underline" href={child.pullRequest.url}>
                      {child.pullRequest.repository}#{String(child.pullRequest.number)}
                    </a>
                  ) : (
                    '—'
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </CardContent>
    </Card>
  )
}

const settlements: Record<Settlement, string> = {
  Fix: 'Fix',
  FollowUp: 'Follow-up',
  Dismiss: 'Dismissed',
}

function placeOf(finding: Finding) {
  if (!finding.file) return null
  const from = finding.fromLine == null ? null : Number(finding.fromLine)
  const to = finding.toLine == null ? null : Number(finding.toLine)
  if (from !== null && to !== null && to > from) return `${finding.file}, lines ${from} to ${to}`
  if (from !== null) return `${finding.file}, line ${from}`
  return finding.file
}

function settlementOf(finding: Finding) {
  if (!finding.settledAs) return 'Not settled yet'
  if (finding.settledAs === 'Fix') return finding.fixRound == null ? 'Fix, still open' : `Fix, made in fix round ${String(finding.fixRound)}`
  return settlements[finding.settledAs]
}

function issueOf(url: string) {
  const match = /^https:\/\/github\.com\/([^/]+\/[^/]+)\/issues\/(\d+)$/.exec(url)
  return match ? `${match[1]}#${match[2]}` : url
}

function FindingsCard({ workItem, nameOf }: { workItem: WorkItem; nameOf: (userId: string | null | undefined) => string }) {
  const findings = workItem.findings ?? []
  if (findings.length === 0) return null
  return (
    <Card>
      <CardHeader>
        <CardTitle>Findings</CardTitle>
        <CardDescription>What its Reviewers raised, and how the Lead’s triage, or a User, settled each.</CardDescription>
      </CardHeader>
      <CardContent>
        <ul aria-label="Findings" className="flex flex-col gap-4">
          {findings.map((finding) => (
            <li key={finding.number} className="flex flex-col gap-1 text-sm">
              <p className="flex flex-wrap items-center gap-2 font-medium">
                <span>
                  Finding {String(finding.number)}: {finding.title}
                </span>
                {finding.blocking && <Badge variant="destructive">blocking</Badge>}
              </p>
              <span className="text-muted-foreground text-xs">
                {[`Round ${String(finding.round)}`, `by the ${finding.reviewerName ?? 'Reviewer'}`, placeOf(finding) && `at ${placeOf(finding)}`]
                  .filter(Boolean)
                  .join(' · ')}
              </span>
              <Markdown>{finding.detail}</Markdown>
              <div className="flex flex-col gap-1 border-l-2 pl-3">
                <span className="flex flex-wrap items-center gap-2">
                  <Badge variant={finding.settledAs === 'Fix' && finding.fixRound == null ? 'destructive' : 'outline'}>{settlementOf(finding)}</Badge>
                  {finding.followUpUrl && (
                    <a className="underline underline-offset-4" href={finding.followUpUrl}>
                      {issueOf(finding.followUpUrl)}
                    </a>
                  )}
                  {finding.settledByUserId && <span className="text-muted-foreground text-xs">by {nameOf(finding.settledByUserId)}</span>}
                </span>
                {finding.reason && <span>{finding.reason}</span>}
              </div>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}

function QuestionsCard({ workItem, nameOf }: { workItem: WorkItem; nameOf: (userId: string | null | undefined) => string }) {
  if (workItem.questions.length === 0) return null
  return (
    <Card>
      <CardHeader>
        <CardTitle>Questions</CardTitle>
        <CardDescription>What its Runs asked, and the answers they got.</CardDescription>
      </CardHeader>
      <CardContent>
        <ul aria-label="Questions" className="flex flex-col gap-3">
          {workItem.questions.map((question) => (
            <li key={question.id} className="flex flex-col gap-1 text-sm">
              <span className="text-muted-foreground text-xs">
                {question.phase} asked on {momentOf(question.askedAt)}
              </span>
              <Markdown>{question.text}</Markdown>
              {question.answer ? (
                <div className="border-l-2 pl-3">
                  <Markdown>{question.answer}</Markdown>
                  <span className="text-muted-foreground block text-xs">
                    answered by {nameOf(question.answeredByUserId)}
                    {question.answeredAt && ` on ${momentOf(question.answeredAt)}`}
                  </span>
                </div>
              ) : (
                <Badge variant="destructive">Not answered yet</Badge>
              )}
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}

function PullRequestCard({ workItem }: { workItem: WorkItem }) {
  const pull = workItem.pullRequest
  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>Pull request</CardTitle>
        <CardDescription>
          {pull ? (
            <>
              <a className="underline underline-offset-4" href={pull.url}>
                {pull.repository}#{String(pull.number)}
              </a>{' '}
              is {pull.state === 'ClosedUnmerged' ? 'closed without being merged' : pull.state.toLowerCase()}
              {workItem.doneAt && `; the Work Item was done on ${momentOf(workItem.doneAt)}`}.
            </>
          ) : (
            'None yet: Implement opens one.'
          )}
        </CardDescription>
      </CardHeader>
    </Card>
  )
}
