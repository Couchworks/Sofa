import type { components } from '@/api/schema'
import { countOf } from '@/lib/figures'

type UsageFigures = components['schemas']['UsageFigures']

export function RunsWithoutFigures({ total }: { total: UsageFigures }) {
  const withoutFigures = Number(total.runsWithoutFigures)
  return (
    <div className="text-muted-foreground flex flex-col gap-1 text-xs">
      <p>Costs are each Run’s agent’s own estimates, at API prices for a subscription Runner’s Runs.</p>
      {withoutFigures > 0 && (
        <p>
          {`${countOf(withoutFigures)} of these ${countOf(total.runs)} Runs kept no figures: they ended before Sofa counted what Runs spend, or without their agent’s result.`}
        </p>
      )}
    </div>
  )
}
