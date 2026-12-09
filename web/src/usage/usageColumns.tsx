import { createColumnHelper, tableFeatures } from '@tanstack/react-table'
import type { components } from '@/api/schema'
import { costOf, countOf, durationOf } from '@/lib/figures'

type NamedUsageRow = components['schemas']['NamedUsageRow']
type UsageFigures = components['schemas']['UsageFigures']
type Figure = number | string

export const usageTableFeatures = tableFeatures({})

const column = createColumnHelper<typeof usageTableFeatures, NamedUsageRow>()

const estimated = (cost: Figure) => costOf({ cost, atApiPrices: false })

const noPrice = 'No price'

const hasNoPrice = (figures: UsageFigures) => Number(figures.runs) > 0 && Number(figures.runsWithoutPrice ?? 0) === Number(figures.runs)

export const figureColumns: { id: string; header: string; of: (figures: UsageFigures) => Figure; shown: (figure: Figure) => string }[] = [
  { id: 'runs', header: 'Runs', of: (figures) => figures.runs, shown: countOf },
  { id: 'duration', header: 'Duration', of: (figures) => figures.durationMs, shown: durationOf },
  { id: 'input', header: 'Input', of: (figures) => figures.inputTokens, shown: countOf },
  { id: 'output', header: 'Output', of: (figures) => figures.outputTokens, shown: countOf },
  { id: 'cacheRead', header: 'Cache read', of: (figures) => figures.cacheReadTokens, shown: countOf },
  { id: 'cacheWritten', header: 'Cache written', of: (figures) => figures.cacheWrittenTokens, shown: countOf },
  { id: 'cost', header: 'Cost', of: (figures) => (hasNoPrice(figures) ? noPrice : figures.cost), shown: (cost) => (cost === noPrice ? noPrice : estimated(cost)) },
  { id: 'screenshots', header: 'Screenshots', of: (figures) => figures.screenshots, shown: countOf },
  { id: 'previewsOpened', header: 'Previews opened', of: (figures) => figures.previewsOpened, shown: countOf },
]

export function usageColumns(named: string) {
  return column.columns([
    column.accessor('name', { header: named, cell: ({ getValue }) => <span className="font-medium">{getValue()}</span> }),
    ...figureColumns.map((figure) =>
      column.accessor((row) => figure.of(row.figures), {
        id: figure.id,
        header: figure.header,
        cell: ({ getValue }) => <span className="tabular-nums whitespace-nowrap">{figure.shown(getValue())}</span>,
      }),
    ),
  ])
}
