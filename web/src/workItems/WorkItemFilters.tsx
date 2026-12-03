import { NativeSelect } from '@/components/NativeSelect'
import { Label } from '@/components/ui/label'
import { useProjects } from '@/projects/queries'
import { useNamedUsers } from '@/team/queries'
import { phases, stateChoices, type WorkItemListSearch } from './listSearch'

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
      <Label className="flex flex-col items-start gap-1.5">
        State
        <NativeSelect value={search.state ?? 'open'} onChange={(event) => onSearchChange({ state: event.target.value as WorkItemListSearch['state'] })}>
          {Object.entries(stateChoices).map(([value, choice]) => (
            <option key={value} value={value}>
              {choice.label}
            </option>
          ))}
        </NativeSelect>
      </Label>
      <Label className="flex flex-col items-start gap-1.5">
        Phase
        <NativeSelect value={search.phase ?? ''} onChange={(event) => onSearchChange({ phase: (event.target.value || undefined) as WorkItemListSearch['phase'] })}>
          <option value="">Any Phase</option>
          {phases.map((phase) => (
            <option key={phase}>{phase}</option>
          ))}
        </NativeSelect>
      </Label>
      {showsProject && (
        <Label className="flex flex-col items-start gap-1.5">
          Project
          <NativeSelect value={search.project ?? ''} onChange={(event) => onSearchChange({ project: event.target.value || undefined })}>
            <option value="">Every Project</option>
            {projects.data?.map((project) => (
              <option key={project.key} value={project.key}>
                {project.key}
              </option>
            ))}
          </NativeSelect>
        </Label>
      )}
      <Label className="flex flex-col items-start gap-1.5">
        Delegated by
        <NativeSelect value={search.delegatedBy ?? ''} onChange={(event) => onSearchChange({ delegatedBy: event.target.value || undefined })}>
          <option value="">Anyone</option>
          {users.data?.map((user) => (
            <option key={user.userId} value={user.userId}>
              {user.name}
            </option>
          ))}
        </NativeSelect>
      </Label>
    </div>
  )
}
