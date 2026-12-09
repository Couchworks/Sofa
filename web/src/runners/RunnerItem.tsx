import { Link } from '@tanstack/react-router'
import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { dollarsOf } from '@/lib/figures'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { BudgetForm } from './BudgetForm'
import { signInCommand } from './signIns'
import { useLimitingRunsAtOnce } from './queries'
import { SignInState } from './SignInState'
import { SignInWarning } from './SignInWarning'

type Runner = components['schemas']['RunnerDetails']
type Budget = components['schemas']['RunnerBudgetSummary']

type RunsAtOnce = { runsAtOnce: string }

export function RunnerItem({ workspaceId, runner, running, budget }: { workspaceId: string; runner: Runner; running?: number; budget?: Budget }) {
  const form = useForm<RunsAtOnce>({ defaultValues: { runsAtOnce: String(runner.runsAtOnce) } })
  const runsAtOnce = useWatch({ control: form.control, name: 'runsAtOnce' })
  const limiting = useLimitingRunsAtOnce()
  const id = `runner-${runner.id}`
  const limit = form.handleSubmit((values) =>
    limiting.mutate({ params: { path: { workspaceId, runnerId: runner.id } }, body: { runsAtOnce: Number(values.runsAtOnce) } }),
  )

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle className="flex flex-wrap items-center gap-2">
          {runner.name}
          <Badge variant="outline">{runner.owner.kind === 'Team' ? 'Team' : 'Personal'}</Badge>
          <Badge variant="outline">{runner.kind === 'Subscription' ? 'Subscription' : 'API key'}</Badge>
          <Badge variant="outline">{runner.vendor}</Badge>
        </CardTitle>
        <CardDescription>{runner.kind === 'ApiKey' ? 'Its API key is saved, and never shown again.' : <SignInState runner={runner} />}</CardDescription>
      </CardHeader>
      <CardContent className="mt-2 flex flex-col gap-3">
        <p className="text-sm">
          <span className="font-medium tabular-nums">{running ?? '…'}</span> of {String(runner.runsAtOnce)} Runs running now ·{' '}
          <Link to="/runs" search={{ runner: runner.name }} className="underline underline-offset-4">
            its Runs
          </Link>
        </p>
        {budget && (
          <p className="text-sm tabular-nums">{`${dollarsOf(budget.spentThisMonth)} of ${dollarsOf(budget.monthlyBudget)} this month`}</p>
        )}
        {runner.kind === 'Subscription' && <SignInWarning runner={runner} />}
        {runner.kind === 'Subscription' && (
          <div className="flex flex-col gap-1">
            <span className="text-muted-foreground text-xs">Sign it in from a terminal on Sofa&apos;s box:</span>
            <code className="bg-muted rounded px-2 py-1 font-mono text-xs break-all">{signInCommand(runner.id)}</code>
          </div>
        )}
        {runner.runsAtOnceIsFixed ? (
          <p className="text-muted-foreground text-sm">It runs one Run at once: its sign-in’s refresh token rotates, so two at once could sign it out.</p>
        ) : (
          <form className="flex items-end gap-2" onSubmit={limit}>
            <Field id={`${id}-runs-at-once`} label="Runs at once" className="flex flex-col gap-1">
              <Input type="number" min={1} className="w-24" {...form.register('runsAtOnce')} />
            </Field>
            <Button type="submit" variant="outline" disabled={Number(runsAtOnce) === runner.runsAtOnce || limiting.isPending}>
              Save
            </Button>
          </form>
        )}
        {limiting.isError && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(limiting.error, 'The limit couldn’t be changed.')}
          </p>
        )}
        <BudgetForm workspaceId={workspaceId} runnerId={runner.id} budget={budget} />
      </CardContent>
    </Card>
  )
}
