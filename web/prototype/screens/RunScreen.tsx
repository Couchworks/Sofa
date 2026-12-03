import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { agentName, contribution, moment, run as runOf, runners, transcript, workItemOfRun } from '../data'
import { set, useParams } from '../nav'
import { Facts, Link, Md, Tabs } from '../bits'
import { Shell } from '../Shell'

export function RunScreen() {
  const params = useParams()
  const run = runOf(params.get('id') ?? '') ?? runOf('01a23875-c16c-7c66-a3fe-c20ae1344ac2')
  const item = workItemOfRun(run)
  const tab = params.get('tab') ?? 'contribution'
  const made = contribution(run.id)
  const lines = transcript(run.id)?.entries ?? []
  const crumbs = [
    { label: item?.projectKey ?? 'Project', to: { screen: 'work-items', project: item?.projectKey ?? '' } },
    { label: item?.key ?? 'Work Item', to: { screen: 'work-item', key: item?.key ?? '' } },
    { label: `${run.phase} · ${agentName(run.agentId)}` },
  ]
  return (
    <Shell section="runs" crumbs={crumbs} actions={run.waitsForRetry ? <Button size="sm">Retry</Button> : run.state === 'Running' ? <Button size="sm" variant="outline">Stop</Button> : null}>
      <div className="flex flex-col gap-1">
        <span className="text-muted-foreground text-xs">
          Run of <Link to={{ screen: 'work-item', key: item?.key ?? '' }} className="font-mono">{item?.key}</Link> in {run.phase}
        </span>
        <h1 className="font-heading flex flex-wrap items-center gap-2 text-xl font-medium">
          {agentName(run.agentId)}
          <Badge variant={run.state === 'Finished' ? 'secondary' : 'destructive'}>{run.state}{run.outcome ? `: ${run.outcome}` : ''}</Badge>
        </h1>
      </div>
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_16rem]">
        <div className="flex min-w-0 flex-col gap-4">
          <Tabs
            tabs={[
              { key: 'contribution', label: 'Contribution' },
              { key: 'transcript', label: 'Transcript', count: lines.length },
              { key: 'brief', label: 'Brief' },
            ]}
            current={tab}
            onChange={(next) => set({ tab: next })}
          />
          {tab === 'contribution' && (made ? <Md text={made.markdown} /> : <p className="text-muted-foreground text-sm">No Contribution: it ended {run.state.toLowerCase()}{run.why ? `, ${run.why}` : ''}.</p>)}
          {tab === 'brief' && <pre className="bg-muted/50 overflow-x-auto rounded-lg p-3 text-xs whitespace-pre-wrap">{run.brief}</pre>}
          {tab === 'transcript' && (
            <ol className="flex flex-col gap-2 text-sm">
              {lines.map((entry: any) => (
                <li key={entry.line} className={`rounded-lg border p-2 ${entry.role === 'System' ? 'bg-muted/40' : ''}`}>
                  <p className="text-muted-foreground mb-1 flex gap-2 text-xs">
                    <span className="font-medium">{entry.toolName ?? entry.role}</span>
                    <span className="ml-auto">{moment(entry.at)}</span>
                  </p>
                  {entry.text && <p className="line-clamp-6 whitespace-pre-wrap">{entry.text}</p>}
                  {entry.toolInput && <pre className="text-muted-foreground line-clamp-3 overflow-hidden text-xs whitespace-pre-wrap">{entry.toolInput}</pre>}
                  {entry.toolResult && (
                    <details className="mt-1 text-xs">
                      <summary className="text-muted-foreground cursor-pointer">Result</summary>
                      <pre className="overflow-x-auto whitespace-pre-wrap">{entry.toolResult}</pre>
                    </details>
                  )}
                </li>
              ))}
            </ol>
          )}
        </div>
        <aside>
          <Facts
            items={[
              ['Model', run.model],
              ['Sandbox', run.sandbox],
              ['Runner', runners.find((r) => r.id === run.runnerId)?.name ?? '—'],
              ['Priority', run.priority],
              ['Attempt', `${run.attempt}, ${run.retriesLeft} retries left`],
              ['Queued', moment(run.queuedAt)],
              ['Started', moment(run.startedAt)],
              ['Ended', moment(run.endedAt)],
            ]}
          />
        </aside>
      </div>
    </Shell>
  )
}
