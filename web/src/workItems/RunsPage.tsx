import { useMemo } from 'react'
import { EmptyState } from '@/components/EmptyState'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { NativeSelect } from '@/components/NativeSelect'
import { Label } from '@/components/ui/label'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { useRuns } from './queries'
import { runsMatching, runStateChoices, runStatesOf, type RunListSearch } from './runListSearch'
import { RunsTable } from './RunsTable'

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
        <Label className="flex flex-col items-start gap-1.5">
          State
          <NativeSelect value={search.state ?? 'all'} onChange={(event) => onSearchChange({ state: event.target.value === 'all' ? undefined : (event.target.value as RunListSearch['state']) })}>
            {Object.entries(runStateChoices).map(([value, choice]) => (
              <option key={value} value={value}>
                {choice.label}
              </option>
            ))}
          </NativeSelect>
        </Label>
        <Label className="flex flex-col items-start gap-1.5">
          Project
          <NativeSelect value={search.project ?? ''} onChange={(event) => onSearchChange({ project: event.target.value || undefined })}>
            <option value="">Every Project</option>
            {projects.map((project) => (
              <option key={project}>{project}</option>
            ))}
          </NativeSelect>
        </Label>
        <Label className="flex flex-col items-start gap-1.5">
          Runner
          <NativeSelect value={search.runner ?? ''} onChange={(event) => onSearchChange({ runner: event.target.value || undefined })}>
            <option value="">Every Runner</option>
            {runners.map((runner) => (
              <option key={runner}>{runner}</option>
            ))}
          </NativeSelect>
        </Label>
      </div>
      {runs.isPending && <Loading what="the Runs" lines={6} />}
      {runs.isError && <LoadFailed error={runs.error} couldNot="Sofa could not list the Runs." onRetry={runs.refetch} />}
      {runs.data && shown.length === 0 && <EmptyState title="No Run matches.">Runs show here as Work Items move through their Phases.</EmptyState>}
      {shown.length > 0 && <RunsTable runs={shown} />}
    </Page>
  )
}
