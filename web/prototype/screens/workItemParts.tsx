import { useState } from 'react'
import { ChevronRight, GitPullRequest, MessageCircleQuestion } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { contribution, hasWorkItem, moment, project, users } from '../data'
import { Link, Md, StateBadge, summaryOf } from '../bits'

export const nameOf = (id?: string | null) => users.find((u) => u.userId === id)?.name ?? 'a User'

export function phasesOf(item: any) {
  const phases: any[] = project(item.key.split('-')[0]).phases
  return phases.map((phase) => {
    const runs = item.runs.filter((r: any) => r.phase === phase.name)
    const ends = item.phaseEnds.filter((e: any) => e.phase === phase.name)
    const current = item.phase === phase.name && item.state !== 'Done'
    const skipped = runs.length === 0 && !current
    return { ...phase, runs, ends, current, skipped }
  })
}

export function documentOf(item: any, phase: 'Spec' | 'Plan') {
  const end = [...item.phaseEnds].reverse().find((e: any) => e.phase === phase)
  if (!end) return null
  return { end, markdown: contribution(end.runId)?.markdown as string | undefined }
}

export function WaitActions({ item }: { item: any }) {
  if (!item.waiting) return null
  return (
    <div className="flex flex-wrap gap-2">
      {item.waiting.kind === 'Approval' ? (
        <>
          <Button size="sm">Approve the {item.phase}</Button>
          <Button size="sm" variant="outline">Send back…</Button>
        </>
      ) : (
        <Button size="sm">Retry the Run</Button>
      )}
    </div>
  )
}

export function Header({ item }: { item: any }) {
  return (
    <div className="flex flex-col gap-3">
      <div className="flex flex-col gap-1">
        <span className="text-muted-foreground font-mono text-xs">{item.key}</span>
        <h1 className="font-heading text-xl font-medium md:text-2xl">{item.title}</h1>
      </div>
      <div className="text-muted-foreground flex flex-wrap items-center gap-x-3 gap-y-1 text-sm">
        <StateBadge state={item.state} />
        {item.phase && <span>in {item.phase}</span>}
        {item.track && <Badge variant="outline">{item.track} Track</Badge>}
        <a className="underline-offset-4 hover:underline" href={item.request.url}>
          {item.request.repository}#{item.request.number}
        </a>
        {item.root && (
          <span>
            child {item.part?.place} of <Link to={{ screen: 'work-item', key: item.root.key }}>{item.root.key}</Link>
          </span>
        )}
        <span>delegated by {nameOf(item.delegatingUserId)}</span>
      </div>
      {item.waiting && (
        <div className="border-destructive/40 bg-destructive/5 flex flex-col gap-3 rounded-lg border p-3 sm:flex-row sm:items-center sm:justify-between">
          <div className="text-sm">
            <p className="font-medium">Waiting for you since {moment(item.waiting.since)}</p>
            <p className="text-muted-foreground">{item.waiting.why}</p>
          </div>
          <WaitActions item={item} />
        </div>
      )}
    </div>
  )
}

export function RunRow({ run }: { run: any }) {
  return (
    <Link to={{ screen: 'run', id: run.runId }} className="hover:bg-muted/60 flex items-center gap-3 rounded-md px-2 py-1.5 text-sm hover:no-underline">
      <span className="w-28 shrink-0 truncate font-medium sm:w-40">{run.agentName ?? 'Run'}</span>
      <span className="text-muted-foreground hidden flex-1 sm:block">{moment(run.startedAt)}</span>
      <Badge variant={run.endedAs?.startsWith('Finished') ? 'secondary' : run.endedAs ? 'destructive' : 'default'}>{run.endedAs ?? 'Under way'}</Badge>
      <ChevronRight className="text-muted-foreground size-4" />
    </Link>
  )
}

const stepWords: Record<string, string> = {
  Solo: '',
  Panel: 'Panel',
  Synthesis: 'Synthesis',
  Discussion: 'Discussion',
  Revision: 'Revision',
  Triage: 'Triage',
}

export function stepsOf(runs: any[]) {
  const steps: { label: string; runs: any[] }[] = []
  for (const run of runs) {
    const label = [run.round ? `Round ${run.round}` : '', stepWords[run.step] ?? run.step].filter(Boolean).join(' · ')
    const last = steps.at(-1)
    if (last && last.label === label) last.runs.push(run)
    else steps.push({ label, runs: [run] })
  }
  return steps
}

export function PhaseRow({ phase, open: startOpen = false }: { phase: any; open?: boolean }) {
  const [open, setOpen] = useState(startOpen)
  const end = phase.ends.at(-1)
  return (
    <div className="flex flex-col">
      <button onClick={() => setOpen(!open)} disabled={phase.skipped} className="hover:bg-muted/50 flex items-center gap-3 rounded-md px-2 py-2 text-left text-sm disabled:hover:bg-transparent">
        <span className={`size-2.5 shrink-0 rounded-full ${phase.current ? 'bg-destructive' : end ? 'bg-emerald-500' : 'bg-muted-foreground/30'}`} />
        <span className="w-24 shrink-0 font-medium">{phase.name}</span>
        <span className="text-muted-foreground min-w-0 flex-1 truncate">
          {phase.skipped
            ? 'skipped'
            : end
              ? `${end.outcome} · ${end.standing === 'Approved' ? `approved by ${nameOf(end.decidedByUserId)}` : end.standing === 'AwaitsApproval' ? 'waits at its Gate' : 'went on'} · ${moment(end.endedAt)}`
              : 'under way'}
          {end?.ranOutOfRounds && ' · ran out of rounds'}
        </span>
        {!phase.skipped && <span className="text-muted-foreground text-xs">{phase.runs.length} Runs</span>}
        {!phase.skipped && <ChevronRight className={`text-muted-foreground size-4 transition-transform ${open ? 'rotate-90' : ''}`} />}
      </button>
      {open && (
        <div className="ml-6 flex flex-col gap-2 border-l pb-2 pl-3">
          {stepsOf(phase.runs).map((step, index) => (
            <div key={index}>
              {step.label && <p className="text-muted-foreground px-2 pt-1 text-xs">{step.label}</p>}
              {step.runs.map((run) => (
                <RunRow key={run.runId} run={run} />
              ))}
            </div>
          ))}
        </div>
      )}
    </div>
  )
}

export function PlanChildren({ children }: { children: any[] }) {
  return (
    <ol className="flex flex-col gap-2">
      {children.map((child, index) => (
        <li key={index} className="rounded-lg border p-3 text-sm">
          <p className="font-medium">
            {index + 1}. {child.title.replace(/^[A-Z]+-\d+: /, '')}
            {child.blockedBy?.length > 0 && <span className="text-muted-foreground font-normal"> · after {child.blockedBy.join(', ')}</span>}
          </p>
          <p className="text-muted-foreground mt-1 line-clamp-3">{child.covers}</p>
        </li>
      ))}
    </ol>
  )
}

export function Document({ markdown, collapsed: startCollapsed = false }: { markdown?: string; collapsed?: boolean }) {
  const [collapsed, setCollapsed] = useState(startCollapsed)
  if (!markdown) return <p className="text-muted-foreground text-sm">Not read in this prototype.</p>
  if (collapsed)
    return (
      <div className="flex flex-col gap-2">
        <Md text={summaryOf(markdown)} />
        <button className="self-start text-sm underline underline-offset-4" onClick={() => setCollapsed(false)}>
          Read it all ({Math.round(markdown.length / 1000)}k characters)
        </button>
      </div>
    )
  return <Md text={markdown} />
}

export function Findings({ item }: { item: any }) {
  return (
    <div className="flex flex-col divide-y rounded-lg border">
      {item.findings.map((finding: any) => (
        <details key={finding.number} className="group p-3">
          <summary className="flex cursor-pointer flex-wrap items-center gap-2 text-sm">
            <span className="text-muted-foreground font-mono text-xs">#{finding.number}</span>
            <span className="flex-1 font-medium">{finding.title}</span>
            {finding.blocking && <Badge variant="destructive">blocking</Badge>}
            <Badge variant="outline">{finding.settledAs ?? 'open'}</Badge>
          </summary>
          <div className="mt-2 flex flex-col gap-2 text-sm">
            <p className="text-muted-foreground text-xs">
              Round {finding.round} · {finding.reviewerName}
              {finding.file && ` · ${finding.file}:${finding.fromLine}`}
            </p>
            <Md text={finding.detail} />
            {finding.reason && (
              <div className="bg-muted/50 rounded-md p-2">
                <p className="text-xs font-medium">{finding.settledAs}</p>
                <Md text={finding.reason} />
              </div>
            )}
          </div>
        </details>
      ))}
    </div>
  )
}

export function Questions({ item }: { item: any }) {
  return (
    <div className="flex flex-col gap-3">
      {item.questions.map((question: any) => (
        <div key={question.id} className="flex gap-3 text-sm">
          <MessageCircleQuestion className="text-muted-foreground mt-0.5 size-4 shrink-0" />
          <div className="flex flex-col gap-2">
            <p className="text-muted-foreground text-xs">{question.phase} asked on {moment(question.askedAt)}</p>
            <Md text={question.text} className="line-clamp-6" />
            {question.answer && (
              <blockquote className="border-l-2 pl-3">
                <Md text={question.answer} />
                <p className="text-muted-foreground text-xs">answered by {nameOf(question.answeredByUserId)}, {moment(question.answeredAt)}</p>
              </blockquote>
            )}
          </div>
        </div>
      ))}
    </div>
  )
}

export function PullRequest({ item }: { item: any }) {
  const pr = item.pullRequest
  if (!pr) return <p className="text-muted-foreground text-sm">No pull request yet.</p>
  return (
    <a href={pr.url} className="hover:bg-muted/50 flex items-center gap-3 rounded-lg border p-3 text-sm">
      <GitPullRequest className="size-4" />
      <span className="flex-1">
        {pr.repository}#{pr.number}
        {pr.baseBranch && <span className="text-muted-foreground"> into {pr.baseBranch}</span>}
      </span>
      <Badge variant="secondary">{pr.state}</Badge>
    </a>
  )
}

export function Children({ item }: { item: any }) {
  return (
    <div className="overflow-x-auto rounded-lg border">
      <table className="w-full text-sm">
        <thead className="bg-muted/50 text-muted-foreground text-left text-xs">
          <tr>
            <th className="px-3 py-2 font-medium">Key</th>
            <th className="px-3 py-2 font-medium">Title</th>
            <th className="px-3 py-2 font-medium">State</th>
            <th className="hidden px-3 py-2 font-medium sm:table-cell">Pull request</th>
          </tr>
        </thead>
        <tbody className="divide-y">
          {item.children.map((child: any) => (
            <tr key={child.key}>
              <td className="px-3 py-2 font-mono">
                {hasWorkItem(child.key) ? <Link to={{ screen: 'work-item', key: child.key }}>{child.key}</Link> : child.key}
              </td>
              <td className="px-3 py-2">{child.title.replace(`${item.key}: `, '')}</td>
              <td className="px-3 py-2">
                <StateBadge state={child.state} />
              </td>
              <td className="hidden px-3 py-2 sm:table-cell">
                {child.pullRequest && (
                  <a className="underline-offset-4 hover:underline" href={child.pullRequest.url}>
                    #{child.pullRequest.number} {child.pullRequest.state.toLowerCase()}
                  </a>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
