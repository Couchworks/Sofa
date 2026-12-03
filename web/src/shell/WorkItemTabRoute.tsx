import { getRouteApi } from '@tanstack/react-router'
import { WorkItemPage } from '@/workItems/WorkItemPage'

const route = getRouteApi('/shell/work-items/$workItemKey/$tab')

export function WorkItemTabRoute() {
  const { workItemKey, tab } = route.useParams()
  return <WorkItemPage workItemKey={workItemKey} tab={tab} />
}
