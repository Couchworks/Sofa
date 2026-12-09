import type { components } from '@/api/schema'
import { countOf } from '@/lib/figures'

type UsageFigures = components['schemas']['UsageFigures']

export function RunsWithoutFigures({ total }: { total: UsageFigures }) {
  const withoutFigures = Number(total.runsWithoutFigures)
  const withoutPrice = Number(total.runsWithoutPrice ?? 0)
  return (
    <div className="text-muted-foreground flex flex-col gap-1 text-xs">
      <p>Costs are estimates of each Run’s agent, or of Sofa from its price table where the agent gives none, at API prices for a subscription Runner’s Runs.</p>
      {withoutFigures > 0 && (
        <p>
          {`${countOf(withoutFigures)} of these ${countOf(total.runs)} Runs kept no figures: they ended before Sofa counted what Runs spend, or without their agent’s result.`}
        </p>
      )}
      {withoutPrice > 0 && (
        <p>{`${countOf(withoutPrice)} of these ${countOf(total.runs)} Runs counted no cost: Sofa’s price table has no price for their model, so only their tokens are counted.`}</p>
      )}
    </div>
  )
}
