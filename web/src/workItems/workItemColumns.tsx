import { Link } from '@tanstack/react-router'
import { createColumnHelper, createExpandedRowModel, createSortedRowModel, rowExpandingFeature, rowSortingFeature, sortFn_alphanumeric, sortFn_text, tableFeatures } from '@tanstack/react-table'
import { ChevronRight, ExternalLink } from 'lucide-react'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { momentOf } from '@/lib/moments'
import { PreviewLink } from './PreviewLink'
import { isWaitingOnAUser, workItemStates } from './words'

type ListedWorkItem = components['schemas']['ListedWorkItem']

export type WorkItemRow = ListedWorkItem & { children: WorkItemRow[] }

export const workItemTableFeatures = tableFeatures({
  rowSortingFeature,
  rowExpandingFeature,
  sortedRowModel: createSortedRowModel(),
  expandedRowModel: createExpandedRowModel(),
  sortFns: { alphanumeric: sortFn_alphanumeric, text: sortFn_text },
})

const column = createColumnHelper<typeof workItemTableFeatures, WorkItemRow>()

export const workItemColumns = column.columns([
  column.accessor('key', {
    header: 'Key',
    sortFn: 'alphanumeric',
    cell: ({ row }) => (
      <span className="flex items-center gap-1 whitespace-nowrap" style={{ paddingLeft: `${row.depth * 1.25}rem` }}>
        {row.getCanExpand() ? (
          <button
            type="button"
            className="text-muted-foreground hover:text-foreground rounded-sm"
            aria-expanded={row.getIsExpanded()}
            aria-label={`${row.getIsExpanded() ? 'Hide' : 'Show'} the children of ${row.original.key}`}
            onClick={row.getToggleExpandedHandler()}
          >
            <ChevronRight aria-hidden className={`size-4 transition-transform ${row.getIsExpanded() ? 'rotate-90' : ''}`} />
          </button>
        ) : (
          <span className="w-4" />
        )}
        <Link to="/work-items/$workItemKey" params={{ workItemKey: row.original.key }} className="font-mono underline-offset-4 hover:underline">
          {row.original.key}
        </Link>
      </span>
    ),
  }),
  column.accessor('title', {
    header: 'Title',
    sortFn: 'text',
    cell: ({ row }) => (
      <span className="flex flex-col">
        <span>{row.depth > 0 ? row.original.title.replace(`${row.original.rootKey}: `, '') : row.original.title}</span>
        {row.subRows.length > 0 && <span className="text-muted-foreground text-xs">{row.subRows.length} children</span>}
      </span>
    ),
  }),
  column.accessor('projectKey', { id: 'projectKey', header: 'Project', enableSorting: false }),
  column.accessor('state', {
    header: 'State',
    sortFn: 'text',
    cell: ({ getValue }) => (
      <Badge variant={getValue() === 'Done' ? 'secondary' : isWaitingOnAUser(getValue()) || getValue() === 'AwaitsDelegation' ? 'destructive' : 'outline'}>
        {workItemStates[getValue()]}
      </Badge>
    ),
  }),
  column.accessor((item) => item.phase ?? '', { id: 'phase', header: 'Phase', sortFn: 'text' }),
  column.accessor((item) => item.delegatedBy?.name ?? '', { id: 'delegatedBy', header: 'Delegated by', enableSorting: false }),
  column.accessor((item) => item.previewAddress ?? '', {
    id: 'preview',
    header: 'Preview',
    enableSorting: false,
    cell: ({ row }) =>
      row.original.previewAddress && (
        <PreviewLink workItemKey={row.original.key} address={row.original.previewAddress} aria-label={`Preview of ${row.original.key}`} className="inline-flex underline-offset-4 hover:underline">
          <ExternalLink aria-hidden className="size-4" />
        </PreviewLink>
      ),
  }),
  column.accessor('openedAt', {
    header: 'Opened',
    sortFn: 'alphanumeric',
    cell: ({ getValue }) => <span className="whitespace-nowrap">{momentOf(getValue())}</span>,
  }),
])
