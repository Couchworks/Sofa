import { getRouteApi } from '@tanstack/react-router'
import { UsagePage } from '@/usage/UsagePage'

const route = getRouteApi('/shell/usage')

export function UsageRoute() {
  const search = route.useSearch()
  const navigate = route.useNavigate()
  return <UsagePage search={search} onSearchChange={(change) => void navigate({ search: (current) => ({ ...current, ...change }), replace: true })} />
}
