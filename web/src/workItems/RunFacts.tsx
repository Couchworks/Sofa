import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { momentOf } from '@/lib/moments'
import { modelAndVendorOf } from './runModel'
import { runStates } from './words'

type RunDetails = components['schemas']['RunDetails']

function modelOf(run: RunDetails) {
  if (!run.model) return 'Chosen when it starts'
  return `${modelAndVendorOf(run)}${run.reasoningEffort ? `, at ${run.reasoningEffort.toLowerCase()} effort` : ''}`
}

type NamedRun = components['schemas']['NamedRun']

export function RunFacts({ named }: { named: NamedRun }) {
  const { run } = named
  const facts: [string, React.ReactNode][] = [
    ['State', runStates[run.state]],
    ...(run.why ? [['Why', run.why] as [string, React.ReactNode]] : []),
    ['Level', run.pinnedVendor ? `${run.level}, pinned to ${run.pinnedVendor}` : run.level],
    ['Model', modelOf(run)],
    ['Sandbox', run.sandbox],
    ['Runner', named.runnerName ?? (run.runnerId ? 'a Runner you can’t see' : 'none yet')],
    ['Attempt', `${String(run.attempt)}, ${String(run.retriesLeft)} retries left`],
    ['Priority', run.priority],
    ['Queued', momentOf(run.queuedAt)],
    ...(run.startedAt ? [['Started', momentOf(run.startedAt)] as [string, React.ReactNode]] : []),
    ...(run.endedAt ? [['Ended', momentOf(run.endedAt)] as [string, React.ReactNode]] : []),
    ...(run.retryOf
      ? [['Retries', <Link key="of" className="underline underline-offset-4" to="/runs/$runId" params={{ runId: run.retryOf }}>an earlier Run</Link>] as [string, React.ReactNode]]
      : []),
    ...(run.retriedBy
      ? [['Retried by', <Link key="by" className="underline underline-offset-4" to="/runs/$runId" params={{ runId: run.retriedBy }}>a later Run</Link>] as [string, React.ReactNode]]
      : []),
  ]
  return (
    <dl aria-label="About the Run" className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
      {facts.map(([term, value]) => (
        <div key={term} className="contents">
          <dt className="text-muted-foreground">{term}</dt>
          <dd>{value}</dd>
        </div>
      ))}
    </dl>
  )
}
