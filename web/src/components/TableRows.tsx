import type { ReactTable, RowData, TableFeatures } from '@tanstack/react-table'
import { TableBody, TableCell, TableRow } from '@/components/ui/table'

export function TableRows<Features extends TableFeatures, Data extends RowData>({
  table,
  hiddenOnPhones,
}: {
  table: ReactTable<Features, Data>
  hiddenOnPhones: Set<string>
}) {
  return (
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
  )
}
