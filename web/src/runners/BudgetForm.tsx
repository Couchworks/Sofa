import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useSettingABudget } from './queries'

type Budget = components['schemas']['RunnerBudgetSummary']

type MonthlyBudget = { monthlyBudget: string }

export function BudgetForm({ workspaceId, runnerId, budget }: { workspaceId: string; runnerId: string; budget?: Budget }) {
  const kept = budget ? String(Number(budget.monthlyBudget)) : ''
  const form = useForm<MonthlyBudget>({ values: { monthlyBudget: kept } })
  const monthlyBudget = useWatch({ control: form.control, name: 'monthlyBudget' })
  const setting = useSettingABudget()
  const id = `runner-${runnerId}-budget`
  const save = form.handleSubmit((values) =>
    setting.mutate({
      params: { path: { workspaceId, runnerId } },
      body: { monthlyBudget: values.monthlyBudget.trim() === '' ? null : Number(values.monthlyBudget) },
    }),
  )

  return (
    <div className="flex flex-col gap-1">
      <form className="flex items-end gap-2" onSubmit={save}>
        <Field id={id} label="Monthly budget ($)" className="flex flex-col gap-1">
          <Input type="number" min={0.01} step={0.01} placeholder="None" className="w-32" {...form.register('monthlyBudget')} />
        </Field>
        <Button type="submit" variant="outline" aria-label="Save budget" disabled={monthlyBudget === kept || setting.isPending}>
          Save
        </Button>
      </form>
      <p className="text-muted-foreground text-xs">Warns in the Inbox at 80% and 100% of it; Runs go on.</p>
      {setting.isError && (
        <p role="alert" className="text-destructive text-sm">
          {problemOf(setting.error, 'The budget couldn’t be saved.')}
        </p>
      )}
    </div>
  )
}
