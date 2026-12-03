import { getRouteApi } from '@tanstack/react-router'
import { InboxPage } from '@/inbox/InboxPage'

const route = getRouteApi('/shell/inbox')

export function InboxRoute() {
  const { project } = route.useSearch()
  return <InboxPage project={project} />
}
