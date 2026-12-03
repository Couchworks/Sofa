import { Link } from '@tanstack/react-router'
import { useMemo } from 'react'
import { EmptyState } from '@/components/EmptyState'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { filtersOf, searchSortedBy, sortingOf, type WorkItemListSearch } from './listSearch'
import { useWorkItemsOfTheWorkspace } from './queries'
import { treeOf } from './tree'
import { WorkItemFilters } from './WorkItemFilters'
import { WorkItemsTable } from './WorkItemsTable'

export function WorkItemsList({
  workspaceId,
  search,
  onSearchChange,
  project,
}: {
  workspaceId: string
  search: WorkItemListSearch
  onSearchChange: (change: WorkItemListSearch) => void
  project?: string
}) {
  const filters = filtersOf(project ? { ...search, project } : search)
  const workItems = useWorkItemsOfTheWorkspace(workspaceId, filters)
  const rows = useMemo(() => treeOf(workItems.data ?? []), [workItems.data])
  const filtered = Boolean(search.state || search.phase || search.delegatedBy || (!project && search.project))

  return (
    <div className="flex flex-col gap-4">
      <WorkItemFilters workspaceId={workspaceId} search={search} onSearchChange={onSearchChange} showsProject={!project} />
      {workItems.isPending && <Loading what="the Work Items" lines={6} />}
      {workItems.isError && <LoadFailed error={workItems.error} couldNot="Sofa could not list the Work Items." onRetry={workItems.refetch} />}
      {workItems.data?.length === 0 &&
        (filtered ? (
          <EmptyState title="No Work Item matches these filters.">
            <Link to="." search={{}} className="underline underline-offset-4">
              Show every Work Item not done yet
            </Link>
          </EmptyState>
        ) : (
          <EmptyState title="No Work Items under way.">Label an issue for Sofa to bring a Request in; it becomes a Work Item here.</EmptyState>
        ))}
      {workItems.data && workItems.data.length > 0 && (
        <WorkItemsTable
          rows={rows}
          sorting={sortingOf(search)}
          onSortingChange={(sorting) => onSearchChange(searchSortedBy(search, sorting))}
          showsProject={!project}
        />
      )}
    </div>
  )
}
