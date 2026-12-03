import { getRouteApi } from '@tanstack/react-router'
import { InboxPage } from '@/inbox/InboxPage'

const route = getRouteApi('/shell/inbox/$itemId')

export function InboxItemRoute() {
  const { itemId } = route.useParams()
  const { project } = route.useSearch()
  return <InboxPage itemId={itemId} project={project} />
}
