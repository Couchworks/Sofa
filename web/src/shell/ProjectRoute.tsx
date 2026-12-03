import { getRouteApi } from '@tanstack/react-router'
import { ProjectPage } from '@/projects/ProjectPage'

const route = getRouteApi('/shell/projects/$projectKey')

export function ProjectRoute() {
  const { projectKey } = route.useParams()
  const search = route.useSearch()
  const navigate = route.useNavigate()
  return <ProjectPage projectKey={projectKey} search={search} onSearchChange={(change) => void navigate({ search: (current) => ({ ...current, ...change }), replace: true })} />
}
