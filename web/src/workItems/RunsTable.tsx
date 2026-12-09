import { useTable } from '@tanstack/react-table'
import type { components } from '@/api/schema'
import { TableHeaders } from '@/components/TableHeaders'
import { TableRows } from '@/components/TableRows'
import { Table } from '@/components/ui/table'
import { runColumns, runTableFeatures } from './runColumns'

type NamedRun = components['schemas']['NamedRun']

const hiddenOnPhones = new Set(['cost', 'tokens', 'model', 'runner', 'when'])

export function RunsTable({ runs }: { runs: NamedRun[] }) {
  const table = useTable({ features: runTableFeatures, columns: runColumns, data: runs, getRowId: (named) => named.run.id })

  return (
    <div className="overflow-hidden rounded-lg border">
      <Table aria-label="Runs">
        <TableHeaders table={table} hiddenOnPhones={hiddenOnPhones} />
        <TableRows table={table} hiddenOnPhones={hiddenOnPhones} />
      </Table>
    </div>
  )
}
