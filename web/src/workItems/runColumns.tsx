import { Link } from '@tanstack/react-router'
import { createColumnHelper, tableFeatures } from '@tanstack/react-table'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { momentOf } from '@/lib/moments'
import { costOf, tokenCountOf, tokensOf } from '@/lib/figures'
import { runStates } from './words'

type NamedRun = components['schemas']['NamedRun']

export const runTableFeatures = tableFeatures({})

const column = createColumnHelper<typeof runTableFeatures, NamedRun>()

export const runColumns = column.columns([
  column.display({
    id: 'run',
    header: 'Run',
    cell: ({ row }) => (
      <Link to="/runs/$runId" params={{ runId: row.original.run.id }} className="font-medium underline-offset-4 hover:underline">
        {row.original.agentName ?? 'A Run'} in {row.original.run.phase}
      </Link>
    ),
  }),
  column.display({
    id: 'workItem',
    header: 'Work Item',
    cell: ({ row }) =>
      row.original.workItemKey ? (
        <Link to="/work-items/$workItemKey" params={{ workItemKey: row.original.workItemKey }} className="font-mono underline-offset-4 hover:underline">
          {row.original.workItemKey}
        </Link>
      ) : (
        <span className="text-muted-foreground">a test Run</span>
      ),
  }),
  column.display({
    id: 'state',
    header: 'State',
    cell: ({ row }) => (
      <span className="flex flex-col items-start gap-1">
        <Badge variant={row.original.run.state === 'Finished' ? 'secondary' : ['Waiting', 'Running'].includes(row.original.run.state) ? 'default' : 'destructive'}>
          {runStates[row.original.run.state]}
          {row.original.run.outcome ? `: ${row.original.run.outcome}` : ''}
        </Badge>
        {row.original.run.why && <span className="text-muted-foreground text-xs">{row.original.run.why}</span>}
      </span>
    ),
  }),
  column.display({
    id: 'cost',
    header: 'Cost',
    cell: ({ row: { original: { run } } }) =>
      run.figures?.unpriced ? (
        'No price'
      ) : run.figures ? (
        <span className="flex flex-col whitespace-nowrap">
          {costOf({ ...run.figures, atApiPrices: false })}
          {run.figures.atApiPrices && <span className="text-muted-foreground text-xs">at API prices</span>}
        </span>
      ) : (
        '—'
      ),
  }),
  column.display({
    id: 'tokens',
    header: 'Tokens',
    cell: ({ row: { original: { run } } }) => (run.figures ? <span className="tabular-nums">{tokenCountOf(tokensOf(run.figures))}</span> : '—'),
  }),
  column.display({
    id: 'model',
    header: 'Model',
    cell: ({ row: { original: { run } } }) =>
      run.model ? (
        <span className="flex flex-col">
          <span className="font-mono text-xs break-all">{run.model}</span>
          <span className="text-muted-foreground text-xs">{run.vendor}</span>
        </span>
      ) : (
        <span className="text-muted-foreground">Not started</span>
      ),
  }),
  column.display({ id: 'runner', header: 'Runner', cell: ({ row }) => row.original.runnerName ?? '—' }),
  column.display({
    id: 'when',
    header: 'Started',
    cell: ({ row }) => <span className="whitespace-nowrap">{momentOf(row.original.run.startedAt ?? row.original.run.queuedAt)}</span>,
  }),
])
