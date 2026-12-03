import { useMemo } from 'react'
import { EmptyState } from '@/components/EmptyState'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { useRuns } from './queries'
import { runsMatching, runStateChoices, runStatesOf, type RunListSearch } from './runListSearch'
import { RunsTable } from './RunsTable'

const filter = 'grid gap-1.5 sm:min-w-44'

const sameNamed = (value: string) => ({ value, label: value })

export function RunsPage({ search, onSearchChange }: { search: RunListSearch; onSearchChange: (change: RunListSearch) => void }) {
  const { workspace } = useWorkspace()
  const runs = useRuns(workspace?.id ?? '', runStatesOf(search))
  const shown = useMemo(() => runsMatching(runs.data ?? [], search), [runs.data, search])
  const projects = [...new Set((runs.data ?? []).map((named) => named.projectKey).filter(Boolean))] as string[]
  const runners = [...new Set((runs.data ?? []).map((named) => named.runnerName).filter(Boolean))] as string[]

  return (
    <Page title="Runs">
      <p className="text-muted-foreground -mt-4 text-sm">The Workspace's latest hundred Runs, newest first.</p>
      <div role="group" aria-label="Filters" className="grid grid-cols-2 gap-3 sm:flex sm:flex-wrap sm:items-end">
        <Field id="runs-state" label="State" className={filter}>
          <Dropdown
            options={Object.entries(runStateChoices).map(([value, choice]) => ({ value, label: choice.label }))}
            value={search.state ?? 'all'}
            onValueChange={(chosen) => onSearchChange({ state: chosen === 'all' ? undefined : (chosen as RunListSearch['state']) })}
          />
        </Field>
        <Field id="runs-project" label="Project" className={filter}>
          <Dropdown options={[{ value: '', label: 'Every Project' }, ...projects.map(sameNamed)]} value={search.project ?? ''} onValueChange={(chosen) => onSearchChange({ project: chosen || undefined })} />
        </Field>
        <Field id="runs-runner" label="Runner" className={filter}>
          <Dropdown options={[{ value: '', label: 'Every Runner' }, ...runners.map(sameNamed)]} value={search.runner ?? ''} onValueChange={(chosen) => onSearchChange({ runner: chosen || undefined })} />
        </Field>
      </div>
      {runs.isPending && <Loading what="the Runs" lines={6} />}
      {runs.isError && <LoadFailed error={runs.error} couldNot="Sofa could not list the Runs." onRetry={runs.refetch} />}
      {runs.data && shown.length === 0 && <EmptyState title="No Run matches.">Runs show here as Work Items move through their Phases.</EmptyState>}
      {shown.length > 0 && <RunsTable runs={shown} />}
    </Page>
  )
}
