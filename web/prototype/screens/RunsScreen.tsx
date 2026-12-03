import { Badge } from '@/components/ui/badge'
import { agentName, moment, runners, runs, workItemOfRun } from '../data'
import { set, useParams } from '../nav'
import { Link } from '../bits'
import { Shell } from '../Shell'

export function RunsScreen() {
  const params = useParams()
  const state = params.get('state') ?? 'all'
  const shown = runs
    .filter((r) => state === 'all' || r.state === state)
    .sort((a, b) => Date.parse(b.queuedAt) - Date.parse(a.queuedAt))
    .slice(0, 40)
  return (
    <Shell section="runs" crumbs={[{ label: 'Runs' }]}>
      <div className="flex flex-wrap gap-2">
        {['all', 'Running', 'Waiting', 'Finished', 'Stopped', 'Refused', 'Failed'].map((s) => (
          <button key={s} onClick={() => set({ state: s })} className={`rounded-full border px-3 py-1 text-sm ${state === s ? 'bg-foreground text-background' : 'hover:bg-muted'}`}>
            {s === 'all' ? 'All' : s}
          </button>
        ))}
      </div>
      <div className="overflow-x-auto rounded-lg border">
        <table className="w-full text-sm">
          <thead className="bg-muted/50 text-muted-foreground text-left text-xs">
            <tr>
              <th className="px-3 py-2 font-medium">Work Item</th>
              <th className="px-3 py-2 font-medium">Agent</th>
              <th className="hidden px-3 py-2 font-medium sm:table-cell">Phase</th>
              <th className="px-3 py-2 font-medium">State</th>
              <th className="hidden px-3 py-2 font-medium md:table-cell">Runner</th>
              <th className="hidden px-3 py-2 font-medium md:table-cell">Started</th>
            </tr>
          </thead>
          <tbody className="divide-y">
            {shown.map((run) => {
              const item = workItemOfRun(run)
              return (
                <tr key={run.id} className="hover:bg-muted/40">
                  <td className="px-3 py-2 font-mono">{item ? <Link to={{ screen: 'work-item', key: item.key }}>{item.key}</Link> : '—'}</td>
                  <td className="px-3 py-2"><Link to={{ screen: 'run', id: run.id }}>{agentName(run.agentId)}</Link></td>
                  <td className="hidden px-3 py-2 sm:table-cell">{run.phase}</td>
                  <td className="px-3 py-2"><Badge variant={run.state === 'Finished' ? 'secondary' : 'destructive'}>{run.state}{run.outcome ? `: ${run.outcome}` : ''}</Badge></td>
                  <td className="text-muted-foreground hidden px-3 py-2 md:table-cell">{runners.find((r) => r.id === run.runnerId)?.name ?? '—'}</td>
                  <td className="text-muted-foreground hidden px-3 py-2 whitespace-nowrap md:table-cell">{moment(run.startedAt)}</td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
      <p className="text-muted-foreground text-xs">The newest 40 of {runs.length}.</p>
    </Shell>
  )
}
