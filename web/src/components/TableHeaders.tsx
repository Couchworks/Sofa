import type { ReactTable, RowData, TableFeatures } from '@tanstack/react-table'
import { TableHead, TableHeader, TableRow } from '@/components/ui/table'

export function TableHeaders<Features extends TableFeatures, Data extends RowData>({
  table,
  hiddenOnPhones,
}: {
  table: ReactTable<Features, Data>
  hiddenOnPhones: Set<string>
}) {
  return (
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
  )
}
