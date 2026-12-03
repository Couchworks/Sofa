import { getRouteApi } from '@tanstack/react-router'
import { RunsPage } from '@/workItems/RunsPage'

const route = getRouteApi('/shell/runs')

export function RunsRoute() {
  const search = route.useSearch()
  const navigate = route.useNavigate()
  return <RunsPage search={search} onSearchChange={(change) => void navigate({ search: (current) => ({ ...current, ...change }), replace: true })} />
}
