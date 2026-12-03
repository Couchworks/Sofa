import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { useProjects } from '@/projects/queries'
import { useNamedUsers } from '@/team/queries'
import { phases, stateChoices, type WorkItemListSearch } from './listSearch'

const filter = 'grid gap-1.5 sm:min-w-44'

export function WorkItemFilters({
  workspaceId,
  search,
  onSearchChange,
  showsProject,
}: {
  workspaceId: string
  search: WorkItemListSearch
  onSearchChange: (change: WorkItemListSearch) => void
  showsProject: boolean
}) {
  const projects = useProjects(workspaceId)
  const users = useNamedUsers(workspaceId)

  return (
    <div role="group" aria-label="Filters" className="grid grid-cols-2 gap-3 sm:flex sm:flex-wrap sm:items-end">
      <Field id="work-items-state" label="State" className={filter}>
        <Dropdown
          options={Object.entries(stateChoices).map(([value, choice]) => ({ value, label: choice.label }))}
          value={search.state ?? 'open'}
          onValueChange={(chosen) => onSearchChange({ state: chosen as WorkItemListSearch['state'] })}
        />
      </Field>
      <Field id="work-items-phase" label="Phase" className={filter}>
        <Dropdown
          options={[{ value: '', label: 'Any Phase' }, ...phases.map((phase) => ({ value: phase, label: phase }))]}
          value={search.phase ?? ''}
          onValueChange={(chosen) => onSearchChange({ phase: (chosen || undefined) as WorkItemListSearch['phase'] })}
        />
      </Field>
      {showsProject && (
        <Field id="work-items-project" label="Project" className={filter}>
          <Dropdown
            options={[{ value: '', label: 'Every Project' }, ...(projects.data ?? []).map((project) => ({ value: project.key, label: project.key }))]}
            value={search.project ?? ''}
            onValueChange={(chosen) => onSearchChange({ project: chosen || undefined })}
          />
        </Field>
      )}
      <Field id="work-items-delegated-by" label="Delegated by" className={filter}>
        <Dropdown
          options={[{ value: '', label: 'Anyone' }, ...(users.data ?? []).map((user) => ({ value: user.userId, label: user.name }))]}
          value={search.delegatedBy ?? ''}
          onValueChange={(chosen) => onSearchChange({ delegatedBy: chosen || undefined })}
        />
      </Field>
    </div>
  )
}
