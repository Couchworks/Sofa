import { api } from '@/api/client'
import { pathOf, workspaceApi } from '@/lib/apiQueries'
import type { Query } from '@tanstack/react-query'

export function isAboutTheInbox(query: Query) {
  return pathOf(query) === `${workspaceApi}/inbox`
}

export function useInbox(workspaceId: string | undefined) {
  return api.useQuery(
    'get',
    '/api/workspaces/{workspaceId}/inbox',
    { params: { path: { workspaceId: workspaceId ?? '' } } },
    { enabled: !!workspaceId },
  )
}
