import { useState } from 'react'
import { Dropdown } from '@/components/Dropdown'
import { EmptyState } from '@/components/EmptyState'
import { Field } from '@/components/Field'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { DayField } from './DayField'
import { useUsage } from './queries'
import { RunsWithoutFigures } from './RunsWithoutFigures'
import { UsageTable } from './UsageTable'
import { breakdownOf, breakdownsFor, monthNamed, monthOf, monthsBefore, periodOf, type UsageSearch } from './usageSearch'

const filter = 'grid gap-1.5 sm:min-w-44'
const aRange = 'range'

export function UsagePage({ search, onSearchChange }: { search: UsageSearch; onSearchChange: (change: UsageSearch) => void }) {
  const { workspace } = useWorkspace()
  const [now] = useState(() => new Date())
  const period = periodOf(search, now)
  const breakdown = breakdownOf(search)
  const usage = useUsage(workspace?.id ?? '', period.from, period.to, breakdown.asked)
  const months = monthsBefore(now)
  const shownMonths = period.month && !months.some((month) => month.value === period.month) ? [...months, { value: period.month, label: monthNamed(period.month) }] : months

  const choosePeriod = (chosen: string) =>
    onSearchChange(
      chosen === aRange
        ? { month: undefined, from: period.from, to: period.to }
        : { month: chosen === monthOf(now) ? undefined : chosen, from: undefined, to: undefined },
    )

  return (
    <Page title="Usage">
      <p className="text-muted-foreground -mt-4 text-sm">What Sofa counted of the work it did, by day in UTC: Runs, what they spent, screenshots taken and Previews opened through Sofa.</p>
      <div role="group" aria-label="Filters" className="grid grid-cols-2 gap-3 sm:flex sm:flex-wrap sm:items-end">
        <Field id="usage-period" label="Period" className={filter}>
          <Dropdown options={[...shownMonths, { value: aRange, label: 'A range of days' }]} value={period.month ?? aRange} onValueChange={choosePeriod} />
        </Field>
        {!period.month && (
          <>
            <DayField id="usage-from" label="From" day={period.from} onDayChange={(from) => onSearchChange({ from })} />
            <DayField id="usage-to" label="To" day={period.to} onDayChange={(to) => onSearchChange({ to })} />
          </>
        )}
        <Field id="usage-breakdown" label="Breakdown" className={filter}>
          <Dropdown
            options={breakdownsFor(workspace?.isAdmin ?? false)}
            value={breakdown.value}
            onValueChange={(chosen) => onSearchChange({ by: chosen === 'project' ? undefined : (chosen as UsageSearch['by']) })}
          />
        </Field>
      </div>
      {usage.isPending && <Loading what="the Usage" lines={4} />}
      {usage.isError && <LoadFailed error={usage.error} couldNot="Sofa could not add up the Usage." onRetry={usage.refetch} />}
      {usage.data && usage.data.rows.length === 0 && <EmptyState title="Nothing was counted in this period.">Runs count on the day they end.</EmptyState>}
      {usage.data && usage.data.rows.length > 0 && (
        <>
          <UsageTable usage={usage.data} named={usage.data.by} />
          <RunsWithoutFigures total={usage.data.total} />
        </>
      )}
    </Page>
  )
}
