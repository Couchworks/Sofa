import { functionalUpdate, useTable, type SortingState } from '@tanstack/react-table'
import { ArrowDown, ArrowUp } from 'lucide-react'
import { useMemo } from 'react'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { workItemColumns, workItemTableFeatures, type WorkItemRow } from './workItemColumns'

const hiddenOnPhones = new Set(['projectKey', 'phase', 'delegatedBy', 'openedAt'])

export function WorkItemsTable({
  rows,
  sorting,
  onSortingChange,
  showsProject,
}: {
  rows: WorkItemRow[]
  sorting: SortingState
  onSortingChange: (sorting: SortingState) => void
  showsProject: boolean
}) {
  const columns = useMemo(() => (showsProject ? workItemColumns : workItemColumns.filter((column) => column.id !== 'projectKey')), [showsProject])
  const table = useTable({
    features: workItemTableFeatures,
    columns,
    data: rows,
    getSubRows: (row) => row.children,
    getRowId: (row) => row.key,
    initialState: { expanded: true },
    state: { sorting },
    onSortingChange: (updater) => onSortingChange(functionalUpdate(updater, sorting)),
    enableSortingRemoval: false,
  })

  return (
    <div className="overflow-hidden rounded-lg border">
      <Table aria-label="Work Items">
        <TableHeader className="bg-muted/50">
          {table.getHeaderGroups().map((group) => (
            <TableRow key={group.id}>
              {group.headers.map((header) => {
                const sorted = header.column.getIsSorted()
                return (
                  <TableHead
                    key={header.id}
                    aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : undefined}
                    className={hiddenOnPhones.has(header.column.id) ? 'hidden md:table-cell' : ''}
                  >
                    {header.column.getCanSort() ? (
                      <button type="button" className="hover:text-foreground flex items-center gap-1" onClick={header.column.getToggleSortingHandler()}>
                        <table.FlexRender header={header} />
                        {sorted === 'asc' && <ArrowUp aria-hidden className="size-3" />}
                        {sorted === 'desc' && <ArrowDown aria-hidden className="size-3" />}
                      </button>
                    ) : (
                      <table.FlexRender header={header} />
                    )}
                  </TableHead>
                )
              })}
            </TableRow>
          ))}
        </TableHeader>
        <TableBody>
          {table.getRowModel().rows.map((row) => (
            <TableRow key={row.id}>
              {row.getAllCells().map((cell) => (
                <TableCell key={cell.id} className={`whitespace-normal ${hiddenOnPhones.has(cell.column.id) ? 'hidden md:table-cell' : ''}`}>
                  <table.FlexRender cell={cell} />
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  )
}
