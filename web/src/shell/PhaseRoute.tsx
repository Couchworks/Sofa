import { getRouteApi } from '@tanstack/react-router'
import { PhasePage } from '@/projects/PhasePage'

const route = getRouteApi('/shell/projects/$projectKey/settings/phases/$phase')

export function PhaseRoute() {
  const { projectKey, phase } = route.useParams()
  return <PhasePage projectKey={projectKey} phase={phase} />
}
