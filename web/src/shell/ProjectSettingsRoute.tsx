import { getRouteApi } from '@tanstack/react-router'
import { ProjectSettingsPage } from '@/projects/ProjectSettingsPage'

const route = getRouteApi('/shell/projects/$projectKey/settings')

export function ProjectSettingsRoute() {
  const { projectKey } = route.useParams()
  return <ProjectSettingsPage projectKey={projectKey} />
}
