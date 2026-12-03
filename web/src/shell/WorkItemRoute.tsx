import { getRouteApi } from '@tanstack/react-router'
import { WorkItemPage } from '@/workItems/WorkItemPage'

const route = getRouteApi('/shell/work-items/$workItemKey')

export function WorkItemRoute() {
  const { workItemKey } = route.useParams()
  return <WorkItemPage workItemKey={workItemKey} />
}
