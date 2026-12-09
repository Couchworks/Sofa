import { useTable } from '@tanstack/react-table'
import { useMemo } from 'react'
import type { components } from '@/api/schema'
import { TableHeaders } from '@/components/TableHeaders'
import { TableRows } from '@/components/TableRows'
import { Table, TableCell, TableFooter, TableRow } from '@/components/ui/table'
import { figureColumns, usageColumns, usageTableFeatures } from './usageColumns'

type NamedUsage = components['schemas']['NamedUsage']

const hiddenOnPhones = new Set(['duration', 'input', 'output', 'cacheRead', 'cacheWritten', 'screenshots', 'previewsOpened'])

export function UsageTable({ usage, named }: { usage: NamedUsage; named: string }) {
  const columns = useMemo(() => usageColumns(named), [named])
  const table = useTable({ features: usageTableFeatures, columns, data: [...usage.rows], getRowId: (row) => row.id ?? row.name })

  return (
    <div className="overflow-hidden rounded-lg border">
      <Table aria-label={`Usage by ${named}`}>
        <TableHeaders table={table} hiddenOnPhones={hiddenOnPhones} />
        <TableRows table={table} hiddenOnPhones={hiddenOnPhones} />
        <TableFooter>
          <TableRow>
            <TableCell className="font-medium">Total</TableCell>
            {figureColumns.map((figure) => (
              <TableCell key={figure.id} className={`tabular-nums whitespace-nowrap ${hiddenOnPhones.has(figure.id) ? 'hidden md:table-cell' : ''}`}>
                {figure.shown(figure.of(usage.total))}
              </TableCell>
            ))}
          </TableRow>
        </TableFooter>
      </Table>
    </div>
  )
}
