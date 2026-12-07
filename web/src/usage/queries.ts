import { keepPreviousData } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/schema'

type UsageBreakdown = components['schemas']['UsageBreakdown']

export function useUsage(workspaceId: string, from: string, to: string, by: UsageBreakdown) {
  return api.useQuery(
    'get',
    '/api/workspaces/{workspaceId}/usage',
    { params: { path: { workspaceId }, query: { from, to, by } } },
    { enabled: Boolean(workspaceId), placeholderData: keepPreviousData },
  )
}
