import { useTable } from '@tanstack/react-table'
import type { components } from '@/api/schema'
import { TableRows } from '@/components/TableRows'
import { Table, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { runColumns, runTableFeatures } from './runColumns'

type NamedRun = components['schemas']['NamedRun']

const hiddenOnPhones = new Set(['cost', 'tokens', 'runner', 'when'])

export function RunsTable({ runs }: { runs: NamedRun[] }) {
  const table = useTable({ features: runTableFeatures, columns: runColumns, data: runs, getRowId: (named) => named.run.id })

  return (
    <div className="overflow-hidden rounded-lg border">
      <Table aria-label="Runs">
        <TableHeader className="bg-muted/50">
          {table.getHeaderGroups().map((group) => (
            <TableRow key={group.id}>
              {group.headers.map((header) => (
                <TableHead key={header.id} className={hiddenOnPhones.has(header.column.id) ? 'hidden md:table-cell' : ''}>
                  <table.FlexRender header={header} />
                </TableHead>
              ))}
            </TableRow>
          ))}
        </TableHeader>
        <TableRows table={table} hiddenOnPhones={hiddenOnPhones} />
      </Table>
    </div>
  )
}
