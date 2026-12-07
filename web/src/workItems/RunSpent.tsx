import type { components } from '@/api/schema'
import { costOf, countOf, durationOf } from '@/lib/figures'
import { isUnderWay } from './runs'

type RunDetails = components['schemas']['RunDetails']

const tokenKinds = [
  ['Input', 'input'],
  ['Output', 'output'],
  ['Cache read', 'cacheRead'],
  ['Cache written', 'cacheWritten'],
] as const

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
            <dt className="text-muted-foreground">Cost</dt>
            <dd>{costOf(figures)}</dd>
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
          <p className="text-muted-foreground text-xs">Claude Code’s own estimate, from its result.</p>
        </>
      ) : (
        <p className="text-muted-foreground">
          {isUnderWay(run) ? 'Its figures come once it ends.' : 'No figures: Claude Code ended this Run without its result.'}
        </p>
      )}
    </section>
  )
}
