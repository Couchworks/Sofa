import type { Query } from '@tanstack/react-query'
import { api } from '@/api/client'
import { confirming } from '@/lib/confirming'
import { pathOf, useInvalidation, workspaceApi } from '@/lib/apiQueries'

export function isAboutRunners(query: Query) {
  return pathOf(query) === `${workspaceApi}/runners`
}

export function useRunners(workspaceId: string) {
  return api.useQuery('get', '/api/workspaces/{workspaceId}/runners', { params: { path: { workspaceId } } })
}

export function useLimitingRunsAtOnce() {
  const invalidate = useInvalidation()
  return api.useMutation('put', '/api/workspaces/{workspaceId}/runners/{runnerId}/runs-at-once', { onSuccess: confirming('Runs at once changed.', () => invalidate(isAboutRunners)) })
}

export function useAddingASubscriptionRunner() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runners/subscription', { onSuccess: confirming('Subscription Runner added.', () => invalidate(isAboutRunners)) })
}

export function useAddingAnApiKeyRunner() {
  const invalidate = useInvalidation()
  return api.useMutation('post', '/api/workspaces/{workspaceId}/runners/api-key', { onSuccess: confirming('API key Runner added.', () => invalidate(isAboutRunners)) })
}
