import { getRouteApi } from '@tanstack/react-router'
import { WorkItemsPage } from '@/workItems/WorkItemsPage'

const route = getRouteApi('/shell/work-items')

export function WorkItemsRoute() {
  const search = route.useSearch()
  const navigate = route.useNavigate()
  return <WorkItemsPage search={search} onSearchChange={(change) => void navigate({ search: (current) => ({ ...current, ...change }), replace: true })} />
}
