import { getRouteApi } from '@tanstack/react-router'
import { RunPage } from '@/workItems/RunPage'

const route = getRouteApi('/shell/runs/$runId')

export function RunRoute() {
  const { runId } = route.useParams()
  return <RunPage runId={runId} />
}
