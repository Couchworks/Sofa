import type { components } from '@/api/schema'
import { costOf, countOf, durationOf } from '@/lib/figures'
import { agentOfEachVendor, modelAndVendorOf } from './runModel'
import { isUnderWay } from './runs'

type RunDetails = components['schemas']['RunDetails']

const tokenKinds = [
  ['Input', 'input'],
  ['Output', 'output'],
  ['Cache read', 'cacheRead'],
  ['Cache written', 'cacheWritten'],
] as const

type RunFigures = NonNullable<RunDetails['figures']>

const agentOf = ({ vendor }: RunDetails) => agentOfEachVendor[vendor ?? 'Anthropic']

function whereTheCostComesFrom(run: RunDetails, figures: RunFigures) {
  if (figures.unpriced) return `No cost: Sofa’s price table has no price for ${run.model ?? 'its model'}, so only its tokens are counted.`
  if (run.vendor === 'OpenAI') return `Sofa’s estimate, at the prices of its price table for ${run.model ?? 'its model'}; ${agentOf(run)} reports only tokens.`
  return `${agentOf(run)}’s own estimate, from its result.`
}

export function RunSpent({ run }: { run: RunDetails }) {
  const { figures } = run
  return (
    <section aria-labelledby="run-spent" className="mt-6 flex flex-col gap-3 text-sm">
      <h2 id="run-spent" className="font-medium">
        What the Run spent
      </h2>
      {figures ? (
        <>
          <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5">
            <dt className="text-muted-foreground">Ran on</dt>
            <dd>{modelAndVendorOf(run)}</dd>
            <dt className="text-muted-foreground">Cost</dt>
            <dd>{figures.unpriced ? 'None counted' : costOf(figures)}</dd>
            <dt className="text-muted-foreground">Turns</dt>
            <dd>{countOf(figures.turns)}</dd>
            <dt className="text-muted-foreground">Duration</dt>
            <dd>{durationOf(figures.durationMs)}</dd>
          </dl>
          {figures.models.map((model) => (
            <table key={model.model} aria-label={`Tokens of ${model.model}`} className="w-full">
              <caption className="text-muted-foreground mb-1 text-left font-mono text-xs">{model.model}</caption>
              <tbody>
                {tokenKinds.map(([label, kind]) => (
                  <tr key={kind}>
                    <th scope="row" className="text-muted-foreground py-0.5 text-left font-normal">
                      {label}
                    </th>
                    <td className="py-0.5 text-right tabular-nums">{countOf(model[kind])}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          ))}
          <p className="text-muted-foreground text-xs">{whereTheCostComesFrom(run, figures)}</p>
        </>
      ) : (
        <p className="text-muted-foreground">
          {isUnderWay(run) ? 'Its figures come once it ends.' : `No figures: ${agentOf(run)} ended this Run without its result.`}
        </p>
      )}
    </section>
  )
}
